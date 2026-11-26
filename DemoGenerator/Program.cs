using ClosedXML.Excel;
using Xabe.FFmpeg;
using Xabe.FFmpeg.Downloader;

namespace DemoGenerator;

/// <summary>
/// Gera arquivos de demonstração para o Dish Analyzer:
/// - Arquivo Excel no formato Softcom (cartão de comanda + horário)
/// - Vídeo MP4 com frames de pratos em timestamps específicos
/// </summary>
class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("🍽️ Dish Analyzer - Gerador de Demonstração");
        Console.WriteLine("==========================================\n");

        // Diretório de saída
        var outputDir = Path.Combine(Directory.GetCurrentDirectory(), "demo_files");
        Directory.CreateDirectory(outputDir);

        // Diretório de imagens (onde estão as imagens dos pratos)
        var imagesDir = Path.Combine(Directory.GetCurrentDirectory(), "demo_images");
        if (!Directory.Exists(imagesDir))
        {
            Console.WriteLine($"⚠️  Diretório de imagens não encontrado: {imagesDir}");
            Console.WriteLine("Por favor, coloque as imagens dos pratos neste diretório.");
            Console.WriteLine("Nomes esperados: prato1.png, prato2.png, prato3.png");
            return;
        }

        // Verificar se as imagens existem
        var images = new[]
        {
            Path.Combine(imagesDir, "prato1.png"),
            Path.Combine(imagesDir, "prato2.png"),
            Path.Combine(imagesDir, "prato3.png")
        };

        foreach (var img in images)
        {
            if (!File.Exists(img))
            {
                Console.WriteLine($"⚠️  Imagem não encontrada: {img}");
                Console.WriteLine("Por favor, adicione as imagens e tente novamente.");
                return;
            }
        }

        Console.WriteLine("✅ Imagens encontradas\n");

        // 1. Gerar arquivo Excel
        Console.WriteLine("📊 Gerando arquivo Excel de demonstração...");
        var excelPath = Path.Combine(outputDir, "transacoes_softcom.xlsx");
        await GenerateExcelFile(excelPath);
        Console.WriteLine($"✅ Excel gerado: {excelPath}\n");

        // 2. Gerar vídeo MP4
        Console.WriteLine("🎬 Gerando vídeo MP4 de demonstração...");
        Console.WriteLine("   (Isso pode levar alguns minutos na primeira execução)");
        var videoPath = Path.Combine(outputDir, "video_restaurante.mp4");
        await GenerateVideoFile(images, videoPath);
        Console.WriteLine($"✅ Vídeo gerado: {videoPath}\n");

        // Resumo
        Console.WriteLine("==========================================");
        Console.WriteLine("📁 Arquivos de demonstração criados:");
        Console.WriteLine($"   - {excelPath}");
        Console.WriteLine($"   - {videoPath}");
        Console.WriteLine("\n📋 Transações no Excel:");
        Console.WriteLine("   Cartão 0042 - 00:00:05 (Feijoada)");
        Console.WriteLine("   Cartão 0043 - 00:00:15 (Frango Grelhado)");
        Console.WriteLine("   Cartão 0044 - 00:00:25 (Salada Caesar)");
        Console.WriteLine("\n🚀 Pronto para testar o Dish Analyzer!");
        Console.WriteLine("   1. Execute: dotnet run --project DishAnalyzer");
        Console.WriteLine("   2. Acesse: https://localhost:5001");
        Console.WriteLine("   3. Faça upload do vídeo e do Excel");
    }

    /// <summary>
    /// Gera um arquivo Excel no formato Softcom com dados de transação
    /// </summary>
    static async Task GenerateExcelFile(string outputPath)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Transações");

        // Cabeçalhos
        worksheet.Cell(1, 1).Value = "Número do Cartão";
        worksheet.Cell(1, 2).Value = "Horário da Transação";

        // Formatar cabeçalhos
        var headerRange = worksheet.Range(1, 1, 1, 2);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;

        // Dados das transações
        // Os timestamps correspondem aos momentos no vídeo onde cada prato aparece
        var transactions = new[]
        {
            new { Cartao = "0042", Horario = TimeSpan.FromSeconds(5) },   // 00:00:05 - Feijoada
            new { Cartao = "0043", Horario = TimeSpan.FromSeconds(15) },  // 00:00:15 - Frango Grelhado
            new { Cartao = "0044", Horario = TimeSpan.FromSeconds(25) }   // 00:00:25 - Salada Caesar
        };

        for (int i = 0; i < transactions.Length; i++)
        {
            var row = i + 2;
            worksheet.Cell(row, 1).Value = transactions[i].Cartao;
            worksheet.Cell(row, 2).Value = transactions[i].Horario;
            
            // Formatar horário como HH:MM:SS
            worksheet.Cell(row, 2).Style.NumberFormat.Format = "hh:mm:ss";
        }

        // Ajustar largura das colunas
        worksheet.Columns().AdjustToContents();

        // Salvar arquivo
        await Task.Run(() => workbook.SaveAs(outputPath));
    }

    /// <summary>
    /// Gera um vídeo MP4 mostrando cada prato por 10 segundos
    /// Total: 30 segundos (3 pratos × 10 segundos cada)
    /// </summary>
    static async Task GenerateVideoFile(string[] imagePaths, string outputPath)
    {
        // Baixar FFmpeg se necessário
        Console.WriteLine("   Verificando FFmpeg...");
        var ffmpegDir = Path.Combine(Path.GetTempPath(), "DishAnalyzer", "ffmpeg");
        Directory.CreateDirectory(ffmpegDir);
        FFmpeg.SetExecutablesPath(ffmpegDir);

        try
        {
            await FFmpegDownloader.GetLatestVersion(FFmpegVersion.Official, ffmpegDir);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"   ⚠️  Não foi possível baixar FFmpeg: {ex.Message}");
            Console.WriteLine("   Tentando continuar com FFmpeg existente...");
        }

        // Criar um vídeo para cada imagem (10 segundos cada)
        var tempVideos = new List<string>();

        for (int i = 0; i < imagePaths.Length; i++)
        {
            var tempVideo = Path.Combine(Path.GetTempPath(), $"temp_prato_{i}.mp4");
            Console.WriteLine($"   Criando segmento {i + 1}/{imagePaths.Length}...");

            // Usar argumentos customizados para criar vídeo a partir de imagem
            // -loop 1: faz a imagem repetir infinitamente
            // -i: input da imagem
            // -c:v libx264: codec de vídeo
            // -t 10: duração de 10 segundos
            // -pix_fmt yuv420p: formato de pixel compatível
            // -an: sem áudio
            var arguments = $"-loop 1 -i \"{imagePaths[i]}\" -c:v libx264 -t 10 -pix_fmt yuv420p -vf scale=1024:1024 -an \"{tempVideo}\"";
            
            await FFmpeg.Conversions.New().Start(arguments);
            tempVideos.Add(tempVideo);
        }

        // Concatenar todos os vídeos usando arquivo de lista (método mais confiável)
        Console.WriteLine("   Concatenando segmentos...");
        var concatListPath = Path.Combine(Path.GetTempPath(), "concat_list.txt");
        
        // Criar arquivo de lista para concatenação
        var concatList = string.Join(Environment.NewLine, 
            tempVideos.Select(v => $"file '{v}'"));
        await File.WriteAllTextAsync(concatListPath, concatList);

        // Usar concat demuxer para juntar os vídeos
        var concatArguments = $"-f concat -safe 0 -i \"{concatListPath}\" -c copy \"{outputPath}\"";
        await FFmpeg.Conversions.New().Start(concatArguments);

        // Limpar arquivos temporários
        foreach (var tempVideo in tempVideos)
        {
            try
            {
                File.Delete(tempVideo);
            }
            catch
            {
                // Ignorar erros de limpeza
            }
        }
        
        try
        {
            File.Delete(concatListPath);
        }
        catch
        {
            // Ignorar erros de limpeza
        }
    }
}
