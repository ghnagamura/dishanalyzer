using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

// Verificar argumento
if (args.Length == 0)
{
    Console.WriteLine("❌ Uso: EdamamTest <caminho-da-imagem>");
    Console.WriteLine();
    Console.WriteLine("Exemplos:");
    Console.WriteLine("  EdamamTest prato.jpg");
    Console.WriteLine("  EdamamTest /caminho/para/imagem.png");
    Console.WriteLine("  EdamamTest demo_images/prato1.png");
    return;
}

var imagePath = args[0];

// Verificar se o arquivo existe
if (!File.Exists(imagePath))
{
    Console.WriteLine($"❌ Arquivo não encontrado: {imagePath}");
    return;
}

// Carregar configuração (User Secrets)
var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>()
    .AddJsonFile("appsettings.json", optional: true)
    .Build();

var appId = config["Edamam:AppId"];
var appKey = config["Edamam:AppKey"];

if (string.IsNullOrEmpty(appId) || string.IsNullOrEmpty(appKey))
{
    Console.WriteLine("❌ Credenciais Edamam não configuradas!");
    Console.WriteLine();
    Console.WriteLine("Execute:");
    Console.WriteLine("  dotnet user-secrets set \"Edamam:AppId\" \"SEU_APP_ID\"");
    Console.WriteLine("  dotnet user-secrets set \"Edamam:AppKey\" \"SEU_APP_KEY\"");
    return;
}

Console.WriteLine($"📷 Imagem: {imagePath}");
Console.WriteLine($"🔑 AppId: {appId[..Math.Min(8, appId.Length)]}...");
Console.WriteLine();

// Ler imagem
var imageBytes = await File.ReadAllBytesAsync(imagePath);
var fileSize = new FileInfo(imagePath).Length;
Console.WriteLine($"💾 Tamanho: {fileSize:N0} bytes");
Console.WriteLine();

// Enviar para API
Console.WriteLine("🚀 Enviando para Edamam Vision API...");
Console.WriteLine();

using var httpClient = new HttpClient();
httpClient.Timeout = TimeSpan.FromSeconds(60);

var url = $"https://api.edamam.com/api/vision/v1/nutrients?app_id={Uri.EscapeDataString(appId)}&app_key={Uri.EscapeDataString(appKey)}&beta=true";

using var content = new ByteArrayContent(imageBytes);
content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");

try
{
    var stopwatch = System.Diagnostics.Stopwatch.StartNew();
    var response = await httpClient.PostAsync(url, content);
    stopwatch.Stop();

    var responseContent = await response.Content.ReadAsStringAsync();

    Console.WriteLine($"⏱️  Tempo: {stopwatch.ElapsedMilliseconds}ms");
    Console.WriteLine($"📡 Status: {(int)response.StatusCode} {response.StatusCode}");
    Console.WriteLine();

    if (!response.IsSuccessStatusCode)
    {
        Console.WriteLine("❌ Erro na API:");
        Console.WriteLine(responseContent);
        return;
    }

    // Mostrar JSON completo
    Console.WriteLine("📋 Resposta JSON completa:");
    Console.WriteLine("─".PadRight(80, '─'));
    
    // Formatar JSON para melhor leitura
    try
    {
        var jsonDoc = JsonDocument.Parse(responseContent);
        var formattedJson = JsonSerializer.Serialize(jsonDoc, new JsonSerializerOptions { WriteIndented = true });
        Console.WriteLine(formattedJson);
    }
    catch
    {
        Console.WriteLine(responseContent);
    }
    
    Console.WriteLine("─".PadRight(80, '─'));
    Console.WriteLine();

    // Fazer parsing simples para mostrar resumo
    Console.WriteLine("📊 Resumo:");
    Console.WriteLine("─".PadRight(80, '─'));

    try
    {
        using var doc = JsonDocument.Parse(responseContent);
        var root = doc.RootElement;

        // Tentar pegar do 'combined' ou 'dishes'
        JsonElement? recipeElement = null;

        if (root.TryGetProperty("combined", out var combined) &&
            combined.TryGetProperty("recipe", out var combinedRecipe))
        {
            recipeElement = combinedRecipe;
        }
        else if (root.TryGetProperty("dishes", out var dishes) &&
                 dishes.GetArrayLength() > 0 &&
                 dishes[0].TryGetProperty("recipe", out var dishRecipe))
        {
            recipeElement = dishRecipe;
        }

        if (recipeElement.HasValue)
        {
            var recipe = recipeElement.Value;

            // Nome do prato
            if (recipe.TryGetProperty("label", out var label))
            {
                Console.WriteLine($"🍽️  Prato: {label.GetString()}");
            }

            // Peso total
            if (recipe.TryGetProperty("totalWeight", out var totalWeight))
            {
                Console.WriteLine($"⚖️  Peso total: {totalWeight.GetDouble():F1}g");
            }

            // Calorias
            if (recipe.TryGetProperty("calories", out var calories))
            {
                Console.WriteLine($"🔥 Calorias: {calories.GetDouble():F0} kcal");
            }

            // Ingredientes
            if (recipe.TryGetProperty("ingredients", out var ingredients))
            {
                Console.WriteLine();
                Console.WriteLine($"🥘 Ingredientes ({ingredients.GetArrayLength()}):");
                
                foreach (var ing in ingredients.EnumerateArray())
                {
                    var food = ing.TryGetProperty("food", out var f) ? f.GetString() : "Desconhecido";
                    var weight = ing.TryGetProperty("weight", out var w) ? w.GetDouble() : 0;
                    var measure = ing.TryGetProperty("measure", out var m) ? m.GetString() : "";
                    var quantity = ing.TryGetProperty("quantity", out var q) ? q.GetDouble() : 0;

                    Console.WriteLine($"   • {food}");
                    Console.WriteLine($"     Peso: {weight:F1}g | Qtd: {quantity:F2} {measure}");
                }
            }
            else
            {
                Console.WriteLine();
                Console.WriteLine("⚠️  Nenhum ingrediente detectado");
            }

            // Diet labels
            if (recipe.TryGetProperty("dietLabels", out var dietLabels) && dietLabels.GetArrayLength() > 0)
            {
                Console.WriteLine();
                Console.WriteLine("🏷️  Diet Labels:");
                foreach (var dl in dietLabels.EnumerateArray())
                {
                    Console.WriteLine($"   • {dl.GetString()}");
                }
            }

            // Health labels
            if (recipe.TryGetProperty("healthLabels", out var healthLabels) && healthLabels.GetArrayLength() > 0)
            {
                Console.WriteLine();
                Console.WriteLine("💚 Health Labels:");
                foreach (var hl in healthLabels.EnumerateArray())
                {
                    Console.WriteLine($"   • {hl.GetString()}");
                }
            }
        }
        else
        {
            Console.WriteLine("❌ Não foi possível fazer parsing da resposta");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Erro ao fazer parsing: {ex.Message}");
    }

    Console.WriteLine("─".PadRight(80, '─'));
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Erro: {ex.Message}");
    if (ex.InnerException != null)
    {
        Console.WriteLine($"   Detalhes: {ex.InnerException.Message}");
    }
}
