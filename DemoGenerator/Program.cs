using ClosedXML.Excel;
using Xabe.FFmpeg;
using Xabe.FFmpeg.Downloader;

namespace DemoGenerator;

/// <summary>
/// Gera arquivos de demonstração MÍNIMOS para testar o Dish Analyzer:
/// - 1 arquivo Excel com 1 transação
/// - 1 vídeo MP4 curto e simples com 1 prato
/// </summary>
class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("🍽️ Dish Analyzer - Gerador de Demo (Versão Rápida)\n");

        var outputDir = Path.Combine(Directory.GetCurrentDirectory(), "demo_files");
        Directory.CreateDirectory(outputDir);

        // Usar apenas a primeira imagem
        var imagePath = Path.Combine(Directory.GetCurrentDirectory(), "demo_images", "prato1.png");
        
        if (!File.Exists(imagePath))
        {
            Console.WriteLine($"❌ Imagem não encontrada: {imagePath}");
            Console.WriteLine("Baixe as imagens primeiro ou use uma imagem própria.");
            return;
        }

        // 1. Gerar Excel simples
        Console.WriteLine("📊 Gerando Excel...");
        var excelPath = Path.Combine(outputDir, "transacoes.xlsx");
        await GenerateSimpleExcel(excelPath);
        Console.WriteLine($"✅ {excelPath}\n");

        // 2. Gerar vídeo simples
        Console.WriteLine("🎬 Gerando vídeo (3 segundos, resolução baixa)...");
        var videoPath = Path.Combine(outputDir, "video.mp4");
        await GenerateSimpleVideo(imagePath, videoPath);
        Console.WriteLine($"✅ {videoPath}\n");

        Console.WriteLine("🎉 Pronto! Teste agora:");
        Console.WriteLine("   dotnet run --project DishAnalyzer");
        Console.WriteLine("   Upload: demo_files/video.mp4 + demo_files/transacoes.xlsx");
        Console.WriteLine();
        Console.WriteLine("💡 Dica: Se os ingredientes não forem detectados, tente:");
        Console.WriteLine("   - Usar imagens de maior resolução (mínimo 1024x1024)");
        Console.WriteLine("   - Boa iluminação e ângulo superior (top-down)");
        Console.WriteLine("   - Fotos reais de pratos em vez de imagens geradas por IA");
    }

    static async Task GenerateSimpleExcel(string outputPath)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Transações");

        // Cabeçalhos
        ws.Cell(1, 1).Value = "Cartão";
        ws.Cell(1, 2).Value = "Horário";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 2).Style.Font.Bold = true;

        // 1 transação no timestamp 00:00:01 (1 segundo)
        ws.Cell(2, 1).Value = "0042";
        ws.Cell(2, 2).Value = TimeSpan.FromSeconds(1);
        ws.Cell(2, 2).Style.NumberFormat.Format = "hh:mm:ss";

        ws.Columns().AdjustToContents();
        await Task.Run(() => workbook.SaveAs(outputPath));
    }

    static async Task GenerateSimpleVideo(string imagePath, string outputPath)
    {
        // Configurar FFmpeg
        var ffmpegDir = Path.Combine(Path.GetTempPath(), "DishAnalyzer", "ffmpeg");
        Directory.CreateDirectory(ffmpegDir);
        FFmpeg.SetExecutablesPath(ffmpegDir);

        try
        {
            await FFmpegDownloader.GetLatestVersion(FFmpegVersion.Official, ffmpegDir);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"   ⚠️  FFmpeg: {ex.Message}");
        }

        // Vídeo simples: 3 segundos, resolução ALTA (1024x1024), sem áudio
        // Resolução alta é importante para a API Edamam Vision detectar ingredientes
        var arguments = $"-loop 1 -i \"{imagePath}\" -c:v libx264 -t 3 -vf scale=1024:1024 -pix_fmt yuv420p -an -preset fast \"{outputPath}\"";
        
        await FFmpeg.Conversions.New().Start(arguments);
    }
}
