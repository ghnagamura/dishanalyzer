using DishAnalyzer.Models;
using DishAnalyzer.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Cryptography;

namespace DishAnalyzer.Pages;

public class IndexModel : PageModel
{
    private readonly IExcelParsingService _excelService;
    private readonly IVideoProcessingService _videoService;
    private readonly IEdamamVisionService _edamamService;
    private readonly IReportGenerationService _reportService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<IndexModel> _logger;
    private readonly IMemoryCache _cache;

    [BindProperty]
    public IFormFile? VideoFile { get; set; }

    [BindProperty]
    public IFormFile? ExcelFile { get; set; }

    public string? ErrorMessage { get; set; }

    // Maximum file sizes
    private const long MaxVideoSizeBytes = 500L * 1024 * 1024; // 500 MB
    private const long MaxExcelSizeBytes = 10L * 1024 * 1024;  // 10 MB

    // Magic numbers for file validation
    private static readonly byte[] Mp4Magic = { 0x00, 0x00, 0x00 }; // ftyp box starts with these bytes (offset 4)
    private static readonly byte[] XlsxMagic = { 0x50, 0x4B, 0x03, 0x04 }; // ZIP (PK\x03\x04)
    private static readonly byte[] XlsMagic = { 0xD0, 0xCF, 0x11, 0xE0 }; // OLE2 Compound Document

    public IndexModel(
        IExcelParsingService excelService,
        IVideoProcessingService videoService,
        IEdamamVisionService edamamService,
        IReportGenerationService reportService,
        IConfiguration configuration,
        ILogger<IndexModel> logger,
        IMemoryCache cache)
    {
        _excelService = excelService;
        _videoService = videoService;
        _edamamService = edamamService;
        _reportService = reportService;
        _configuration = configuration;
        _logger = logger;
        _cache = cache;
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // Validate files exist
        if (VideoFile == null || VideoFile.Length == 0)
        {
            ErrorMessage = "Por favor, selecione um arquivo de vídeo.";
            return Page();
        }

        if (ExcelFile == null || ExcelFile.Length == 0)
        {
            ErrorMessage = "Por favor, selecione o arquivo Excel da Softcom.";
            return Page();
        }

        // Validate file sizes
        if (VideoFile.Length > MaxVideoSizeBytes)
        {
            ErrorMessage = $"O vídeo excede o tamanho máximo de {MaxVideoSizeBytes / (1024 * 1024)} MB.";
            return Page();
        }

        if (ExcelFile.Length > MaxExcelSizeBytes)
        {
            ErrorMessage = $"O arquivo Excel excede o tamanho máximo de {MaxExcelSizeBytes / (1024 * 1024)} MB.";
            return Page();
        }

        // Validate file extensions
        if (!VideoFile.FileName.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase))
        {
            ErrorMessage = "O vídeo deve estar no formato MP4.";
            return Page();
        }

        if (!ExcelFile.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase) &&
            !ExcelFile.FileName.EndsWith(".xls", StringComparison.OrdinalIgnoreCase))
        {
            ErrorMessage = "O arquivo deve estar no formato Excel (.xlsx ou .xls).";
            return Page();
        }

        // Validate magic numbers (file content)
        if (!await ValidateVideoMagicNumber(VideoFile))
        {
            ErrorMessage = "O arquivo de vídeo não é um MP4 válido (conteúdo corrompido ou formato incorreto).";
            return Page();
        }

        if (!await ValidateExcelMagicNumber(ExcelFile))
        {
            ErrorMessage = "O arquivo Excel não é válido (conteúdo corrompido ou formato incorreto).";
            return Page();
        }

        try
        {
            // Create session
            var sessionId = Guid.NewGuid().ToString();
            var tempBaseDir = _configuration["Storage:TempDirectory"] ?? "temp";
            var session = new AnalysisSession
            {
                Id = sessionId,
                // SECURITY: Use only the file name (strip any path components to prevent path traversal)
                VideoFileName = Path.GetFileName(VideoFile.FileName),
                ExcelFileName = Path.GetFileName(ExcelFile.FileName),
                WorkingDirectory = Path.Combine(tempBaseDir, sessionId)
            };
            Directory.CreateDirectory(session.WorkingDirectory);

            // SECURITY: Use sanitized file names (no path traversal possible)
            var safeVideoName = SanitizeFileName(VideoFile.FileName);
            var safeExcelName = SanitizeFileName(ExcelFile.FileName);

            session.VideoPath = Path.Combine(session.WorkingDirectory, safeVideoName);
            var excelPath = Path.Combine(session.WorkingDirectory, safeExcelName);

            // Verify the resolved paths are within the working directory (defense in depth)
            if (!IsPathWithinDirectory(session.VideoPath, session.WorkingDirectory) ||
                !IsPathWithinDirectory(excelPath, session.WorkingDirectory))
            {
                ErrorMessage = "Erro de segurança: caminho de arquivo inválido.";
                _logger.LogWarning("Path traversal attempt detected. VideoPath: {VideoPath}, ExcelPath: {ExcelPath}, WorkingDir: {WorkingDir}",
                    session.VideoPath, excelPath, session.WorkingDirectory);
                return Page();
            }

            using (var videoStream = new FileStream(session.VideoPath, FileMode.Create))
            {
                await VideoFile.CopyToAsync(videoStream);
            }

            using (var excelStream = new FileStream(excelPath, FileMode.Create))
            {
                await ExcelFile.CopyToAsync(excelStream);
            }

            session.Status = SessionStatus.FilesUploaded;

            // Step 1: Parse Excel
            _logger.LogInformation("Parsing Excel file: {FileName}", session.ExcelFileName);
            var transactions = await _excelService.ParseTransactionsAsync(excelPath);
            session.Transactions = transactions;
            session.Status = SessionStatus.TransactionsParsed;
            _logger.LogInformation("Found {Count} transactions", transactions.Count);

            // Step 2: Extract frames
            _logger.LogInformation("Extracting frames from video...");
            var framesDir = Path.Combine(session.WorkingDirectory, "frames");
            session.Frames = await _videoService.ExtractFramesAsync(
                session.VideoPath, transactions, framesDir);
            session.Status = SessionStatus.FramesExtracted;
            _logger.LogInformation("Extracted {Count} frames", session.Frames.Count);

            // Step 3: Analyze each frame with Edamam
            session.Status = SessionStatus.Analyzing;
            _logger.LogInformation("Starting Edamam analysis for {Count} frames...", session.Frames.Count);

            foreach (var frame in session.Frames.Where(f => string.IsNullOrEmpty(f.ErrorMessage)))
            {
                try
                {
                    _logger.LogInformation("Analyzing frame for card {Card} at {Time}",
                        frame.CardNumber, frame.Timestamp);
                    frame.AnalysisResult = await _edamamService.AnalyzeImageAsync(frame.FramePath);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error analyzing frame for card {Card}", frame.CardNumber);
                    frame.ErrorMessage = "Falha na análise da imagem.";
                }
            }

            // Step 4: Generate report
            session.Status = SessionStatus.Completed;
            _logger.LogInformation("Analysis complete. Generating report...");

            // SECURITY: Store session server-side in IMemoryCache (not in client cookies via TempData)
            _cache.Set($"session_{sessionId}", session, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
            });

            return RedirectToPage("Report", new { id = sessionId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during analysis");
            ErrorMessage = "Erro durante a análise. Verifique os arquivos e tente novamente.";
            return Page();
        }
    }

    /// <summary>
    /// Sanitizes a file name to prevent path traversal attacks.
    /// Removes any directory components and dangerous characters.
    /// </summary>
    private static string SanitizeFileName(string fileName)
    {
        // Get only the file name (removes any path components)
        var safeName = Path.GetFileName(fileName);

        // Remove any remaining dangerous characters
        var invalidChars = Path.GetInvalidFileNameChars();
        foreach (var c in invalidChars)
        {
            safeName = safeName.Replace(c.ToString(), "_");
        }

        // Replace spaces with underscores for safety
        safeName = safeName.Replace(" ", "_");

        // Ensure it's not empty
        if (string.IsNullOrWhiteSpace(safeName))
        {
            safeName = $"file_{Guid.NewGuid():N}";
        }

        return safeName;
    }

    /// <summary>
    /// Verifies that a resolved path is within the expected directory.
    /// Defense-in-depth against path traversal.
    /// </summary>
    private static bool IsPathWithinDirectory(string filePath, string directory)
    {
        var fullPath = Path.GetFullPath(filePath);
        var fullDirectory = Path.GetFullPath(directory);

        return fullPath.StartsWith(fullDirectory, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Validates that a video file is actually an MP4 by checking magic bytes.
    /// MP4 files start with a 'ftyp' box: [size:4bytes][ftyp:4bytes]
    /// </summary>
    private static async Task<bool> ValidateVideoMagicNumber(IFormFile file)
    {
        try
        {
            var buffer = new byte[12];
            using var stream = file.OpenReadStream();
            var bytesRead = await stream.ReadAsync(buffer.AsMemory(0, 12));

            if (bytesRead < 12)
                return false;

            // Check for 'ftyp' at offset 4 (bytes 4-7)
            // MP4 format: [size][f][t][y][p][brand...]
            return buffer[4] == 0x66 && // 'f'
                   buffer[5] == 0x74 && // 't'
                   buffer[6] == 0x79 && // 'y'
                   buffer[7] == 0x70;   // 'p'
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Validates that an Excel file is actually an Excel file by checking magic bytes.
    /// .xlsx files are ZIP archives (PK\x03\x04)
    /// .xls files are OLE2 Compound Documents (D0CF11E0)
    /// </summary>
    private static async Task<bool> ValidateExcelMagicNumber(IFormFile file)
    {
        try
        {
            var buffer = new byte[4];
            using var stream = file.OpenReadStream();
            var bytesRead = await stream.ReadAsync(buffer.AsMemory(0, 4));

            if (bytesRead < 4)
                return false;

            // Check for ZIP (xlsx) or OLE2 (xls)
            bool isXlsx = buffer[0] == XlsxMagic[0] && buffer[1] == XlsxMagic[1] &&
                          buffer[2] == XlsxMagic[2] && buffer[3] == XlsxMagic[3];

            bool isXls = buffer[0] == XlsMagic[0] && buffer[1] == XlsMagic[1] &&
                         buffer[2] == XlsMagic[2] && buffer[3] == XlsMagic[3];

            return isXlsx || isXls;
        }
        catch
        {
            return false;
        }
    }
}
