using DishAnalyzer.Models;
using DishAnalyzer.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DishAnalyzer.Pages;

public class IndexModel : PageModel
{
    private readonly IExcelParsingService _excelService;
    private readonly IVideoProcessingService _videoService;
    private readonly IEdamamVisionService _edamamService;
    private readonly IReportGenerationService _reportService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<IndexModel> _logger;

    [BindProperty]
    public IFormFile? VideoFile { get; set; }

    [BindProperty]
    public IFormFile? ExcelFile { get; set; }

    public string? ErrorMessage { get; set; }

    public IndexModel(
        IExcelParsingService excelService,
        IVideoProcessingService videoService,
        IEdamamVisionService edamamService,
        IReportGenerationService reportService,
        IConfiguration configuration,
        ILogger<IndexModel> logger)
    {
        _excelService = excelService;
        _videoService = videoService;
        _edamamService = edamamService;
        _reportService = reportService;
        _configuration = configuration;
        _logger = logger;
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // Validate files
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

        // Validate file types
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

        try
        {
            // Create session
            var session = new AnalysisSession
            {
                VideoFileName = VideoFile.FileName,
                ExcelFileName = ExcelFile.FileName,
                WorkingDirectory = Path.Combine(
                    _configuration["Storage:TempDirectory"] ?? "temp",
                    session: Guid.NewGuid().ToString())
            };
            session.WorkingDirectory = Path.Combine(
                _configuration["Storage:TempDirectory"] ?? "temp",
                session.Id);
            Directory.CreateDirectory(session.WorkingDirectory);

            // Save uploaded files
            session.VideoPath = Path.Combine(session.WorkingDirectory, VideoFile.FileName);
            var excelPath = Path.Combine(session.WorkingDirectory, ExcelFile.FileName);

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
            _logger.LogInformation("Parsing Excel file: {FileName}", ExcelFile.FileName);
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
                    frame.ErrorMessage = ex.Message;
                }
            }

            // Step 4: Generate report
            session.Status = SessionStatus.Completed;
            _logger.LogInformation("Analysis complete. Generating report...");

            // Store session in TempData for the report page
            // In a real app, you'd use a proper session store
            var sessionJson = System.Text.Json.JsonSerializer.Serialize(session);
            TempData["SessionData"] = sessionJson;

            return RedirectToPage("Report");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during analysis");
            ErrorMessage = $"Erro durante a análise: {ex.Message}";
            return Page();
        }
    }
}
