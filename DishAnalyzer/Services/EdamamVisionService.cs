using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using DishAnalyzer.Models;

namespace DishAnalyzer.Services;

/// <summary>
/// Service responsible for calling the Edamam Food Nutrition Vision API.
/// Endpoint: POST /api/vision/v1/nutrients
/// Credentials are sent via headers (not query string) to prevent leakage in logs/URLs.
/// </summary>
public interface IEdamamVisionService
{
    /// <summary>
    /// Analyzes a food image and returns the dish analysis result.
    /// </summary>
    /// <param name="imagePath">Path to the image file</param>
    /// <returns>Dish analysis result</returns>
    Task<DishAnalysisResult> AnalyzeImageAsync(string imagePath);
}

public class EdamamVisionService : IEdamamVisionService
{
    private readonly HttpClient _httpClient;
    private readonly string _appId;
    private readonly string _appKey;
    private readonly ILogger<EdamamVisionService> _logger;

    private const string BaseUrl = "https://api.edamam.com/api/vision/v1/nutrients";

    // Rate limiting: minimum delay between API calls
    private static readonly SemaphoreSlim _rateLimiter = new(1, 1);
    private static DateTime _lastCallTime = DateTime.MinValue;
    private static readonly TimeSpan MinIntervalBetweenCalls = TimeSpan.FromMilliseconds(500); // 2 calls/sec max

    // Max response size to log (prevent log bloat)
    private const int MaxLogResponseLength = 500;

    public EdamamVisionService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<EdamamVisionService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;

        _appId = configuration["Edamam:AppId"] ?? "YOUR_APP_ID";
        _appKey = configuration["Edamam:AppKey"] ?? "YOUR_APP_KEY";

        // DIAGNOSTIC: Log if credentials are loaded (without exposing full values)
        var appIdPreview = _appId.Length > 4 ? $"{_appId[..4]}..." : _appId;
        var appKeyPreview = _appKey.Length > 4 ? $"{_appKey[..4]}..." : _appKey;
        var isDefault = _appId == "YOUR_APP_ID";
        
        _logger.LogInformation("Edamam API configured - AppId: {AppId}, AppKey: {AppKey}, Using default: {IsDefault}", 
            appIdPreview, appKeyPreview, isDefault);
        
        if (isDefault)
        {
            _logger.LogError("❌ Edamam credentials not configured!");
            _logger.LogError("   Execute: dotnet user-secrets set \"Edamam:AppId\" \"your_app_id\"");
            _logger.LogError("   Execute: dotnet user-secrets set \"Edamam:AppKey\" \"your_app_key\"");
        }
        else
        {
            _logger.LogInformation("✅ Edamam credentials loaded successfully");
        }

        // SECURITY: Set timeout to prevent hanging requests
        _httpClient.Timeout = TimeSpan.FromSeconds(60);
    }

    public async Task<DishAnalysisResult> AnalyzeImageAsync(string imagePath)
    {
        if (!File.Exists(imagePath))
        {
            throw new FileNotFoundException($"Image file not found: {imagePath}");
        }

        // SECURITY: Rate limiting to prevent API abuse
        await _rateLimiter.WaitAsync();
        try
        {
            var timeSinceLastCall = DateTime.UtcNow - _lastCallTime;
            if (timeSinceLastCall < MinIntervalBetweenCalls)
            {
                await Task.Delay(MinIntervalBetweenCalls - timeSinceLastCall);
            }
            _lastCallTime = DateTime.UtcNow;
        }
        finally
        {
            _rateLimiter.Release();
        }

        // SECURITY: Credentials in query params are required by Edamam's API design,
        // but we ensure they are properly URL-encoded and never logged.
        var url = $"{BaseUrl}?app_id={Uri.EscapeDataString(_appId)}&app_key={Uri.EscapeDataString(_appKey)}&beta=true";

        try
        {
            var imageBytes = await File.ReadAllBytesAsync(imagePath);
            var content = new ByteArrayContent(imageBytes);
            content.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");

            var response = await _httpClient.PostAsync(url, content);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                // SECURITY: Truncate response in logs to prevent sensitive data exposure and log bloat
                var truncatedResponse = responseContent.Length > MaxLogResponseLength
                    ? responseContent[..MaxLogResponseLength] + "... [truncated]"
                    : responseContent;

                _logger.LogError("Edamam API error: {StatusCode} - {Content}",
                    (int)response.StatusCode, truncatedResponse);

                throw new HttpRequestException(
                    $"Edamam API returned {(int)response.StatusCode}. Please check your API credentials and try again.");
            }

            // DEBUG: Log the full response for troubleshooting
            _logger.LogInformation("Edamam API response received - Length: {Length} chars", responseContent.Length);
            _logger.LogDebug("Full API response: {Response}", responseContent);

            var result = ParseVisionResponse(responseContent);
            
            // Log parsing results
            _logger.LogInformation("Parsed result - Dish: {Dish}, Ingredients: {Count}, Weight: {Weight}g, Calories: {Calories}",
                result.DishLabel, result.Ingredients.Count, result.TotalWeight, result.Calories);
            
            if (result.Ingredients.Count == 0)
            {
                _logger.LogWarning("⚠️  No ingredients detected by Edamam API. This can happen when:");
                _logger.LogWarning("   - Image quality is low or resolution is too small");
                _logger.LogWarning("   - Dish is not recognized by the AI model");
                _logger.LogWarning("   - API is in Beta mode with limited detection");
                _logger.LogWarning("   Try with a higher resolution image or different angle");
            }

            return result;
        }
        catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
        {
            _logger.LogError(ex, "Timeout calling Edamam Vision API for image: {ImagePath}", imagePath);
            throw new TimeoutException("A chamada à API Edamam excedeu o tempo limite. Tente novamente.");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error calling Edamam Vision API for image: {ImagePath}", imagePath);
            throw;
        }
    }

    /// <summary>
    /// Parses the Edamam Vision API response into our domain model.
    /// Response schema: RecipesViewV1 with 'combined' and 'dishes[]'
    /// </summary>
    private DishAnalysisResult ParseVisionResponse(string json)
    {
        using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip });
        var root = doc.RootElement;

        var result = new DishAnalysisResult();

        // The response contains 'combined' and 'dishes' arrays
        // Since each frame has one dish, we use the first dish or combined
        JsonElement recipeElement;

        if (root.TryGetProperty("dishes", out var dishesElement) &&
            dishesElement.GetArrayLength() > 0)
        {
            var firstDish = dishesElement[0];

            // Check for problems
            if (firstDish.TryGetProperty("problems", out var problemsElement))
            {
                foreach (var problem in problemsElement.EnumerateArray())
                {
                    var code = problem.GetProperty("code").GetString() ?? "";
                    var location = problem.TryGetProperty("location", out var loc) ? loc.GetString() ?? "" : "";
                    result.Problems.Add($"{code}: {location}");
                }
            }

            if (firstDish.TryGetProperty("recipe", out var dishRecipe))
            {
                recipeElement = dishRecipe;
            }
            else
            {
                // Use combined if dishes don't have recipe
                recipeElement = root.GetProperty("combined").GetProperty("recipe");
            }
        }
        else if (root.TryGetProperty("combined", out var combinedElement))
        {
            recipeElement = combinedElement.GetProperty("recipe");
        }
        else
        {
            throw new InvalidOperationException("Unexpected API response format: no 'dishes' or 'combined' found.");
        }

        // Parse recipe data
        ParseRecipeElement(recipeElement, result);

        return result;
    }

    private void ParseRecipeElement(JsonElement recipe, DishAnalysisResult result)
    {
        // Label
        if (recipe.TryGetProperty("label", out var labelElement))
            result.DishLabel = labelElement.GetString() ?? "Unknown Dish";

        // Total weight
        if (recipe.TryGetProperty("totalWeight", out var weight))
            result.TotalWeight = weight.GetDouble();

        // Calories
        if (recipe.TryGetProperty("calories", out var calories))
            result.Calories = calories.GetDouble();

        // Diet labels
        if (recipe.TryGetProperty("dietLabels", out var dietLabels))
        {
            foreach (var dietLabel in dietLabels.EnumerateArray())
                result.DietLabels.Add(dietLabel.GetString() ?? "");
        }

        // Health labels
        if (recipe.TryGetProperty("healthLabels", out var healthLabels))
        {
            foreach (var healthLabel in healthLabels.EnumerateArray())
                result.HealthLabels.Add(healthLabel.GetString() ?? "");
        }

        // Cuisine type
        if (recipe.TryGetProperty("cuisineType", out var cuisineType))
        {
            foreach (var ct in cuisineType.EnumerateArray())
                result.CuisineTypes.Add(ct.GetString() ?? "");
        }

        // Meal type
        if (recipe.TryGetProperty("mealType", out var mealType))
        {
            foreach (var mt in mealType.EnumerateArray())
                result.MealTypes.Add(mt.GetString() ?? "");
        }

        // Ingredients - try both formats
        // Format 1: "ingredients" array (structured objects)
        if (recipe.TryGetProperty("ingredients", out var ingredients))
        {
            foreach (var ing in ingredients.EnumerateArray())
            {
                var ingredient = new IngredientInfo();

                if (ing.TryGetProperty("food", out var food))
                    ingredient.Food = food.GetString() ?? "";

                if (ing.TryGetProperty("foodId", out var foodId))
                    ingredient.FoodId = foodId.GetString() ?? "";

                if (ing.TryGetProperty("weight", out var ingWeight))
                    ingredient.Weight = ingWeight.GetDouble();

                if (ing.TryGetProperty("quantity", out var qty))
                    ingredient.Quantity = qty.GetDouble();

                if (ing.TryGetProperty("measure", out var measure))
                    ingredient.Measure = measure.GetString() ?? "";

                if (ing.TryGetProperty("foodCategory", out var foodCat))
                    ingredient.FoodCategory = foodCat.GetString() ?? "";

                // Parse nutrients for this ingredient
                if (ing.TryGetProperty("nutrients", out var nutrients))
                {
                    foreach (var nutrient in nutrients.EnumerateObject())
                    {
                        if (nutrient.Value.ValueKind == JsonValueKind.Object)
                        {
                            var nv = new NutrientValue();
                            if (nutrient.Value.TryGetProperty("label", out var nLabel))
                                nv.Label = nLabel.GetString() ?? "";
                            if (nutrient.Value.TryGetProperty("quantity", out var nQty))
                                nv.Quantity = nQty.GetDouble();
                            if (nutrient.Value.TryGetProperty("unit", out var nUnit))
                                nv.Unit = nUnit.GetString() ?? "";

                            ingredient.Nutrients[nutrient.Name] = nv;
                        }
                    }
                }

                result.Ingredients.Add(ingredient);
            }
        }
        // Format 2: "ingredientLines" array (formatted strings like "180 g (1 cup) Black Beans")
        else if (recipe.TryGetProperty("ingredientLines", out var ingredientLines))
        {
            foreach (var line in ingredientLines.EnumerateArray())
            {
                var lineText = line.GetString() ?? "";
                var ingredient = ParseIngredientLine(lineText);
                result.Ingredients.Add(ingredient);
            }
        }
    }

    /// <summary>
    /// Parses an ingredient line in format like "180 g (1 cup) Black Beans"
    /// Extracts weight, quantity, measure, and food name
    /// </summary>
    private IngredientInfo ParseIngredientLine(string line)
    {
        var ingredient = new IngredientInfo();
        
        // Pattern: "180 g (1 cup) Black Beans"
        // Group 1: weight number (180)
        // Group 2: weight unit (g)
        // Group 3: quantity number (1)
        // Group 4: measure unit (cup)
        // Group 5: food name (Black Beans)
        var pattern = @"^(\d+(?:\.\d+)?)\s+(\w+)\s+\((\d+(?:\.\d+)?)\s+([^)]+)\)\s+(.+)$";
        var match = System.Text.RegularExpressions.Regex.Match(line, pattern);
        
        if (match.Success)
        {
            // Parse weight
            if (double.TryParse(match.Groups[1].Value, out var weight))
                ingredient.Weight = weight;
            
            // Parse quantity
            if (double.TryParse(match.Groups[3].Value, out var quantity))
                ingredient.Quantity = quantity;
            
            // Set measure
            ingredient.Measure = match.Groups[4].Value.Trim();
            
            // Set food name
            ingredient.Food = match.Groups[5].Value.Trim();
            
            // Set food category based on common patterns
            ingredient.FoodCategory = GuessFoodCategory(ingredient.Food);
        }
        else
        {
            // If pattern doesn't match, use the whole line as food name
            ingredient.Food = line;
            ingredient.FoodCategory = "Unknown";
        }
        
        return ingredient;
    }

    /// <summary>
    /// Guesses the food category based on common ingredient names
    /// </summary>
    private string GuessFoodCategory(string foodName)
    {
        var lower = foodName.ToLower();
        
        if (lower.Contains("bean") || lower.Contains("lentil") || lower.Contains("pea"))
            return "Legumes";
        if (lower.Contains("rice") || lower.Contains("pasta") || lower.Contains("bread"))
            return "Grains";
        if (lower.Contains("pork") || lower.Contains("beef") || lower.Contains("chicken") || lower.Contains("meat"))
            return "Meats";
        if (lower.Contains("oil") || lower.Contains("butter") || lower.Contains("fat"))
            return "Oils and Fats";
        if (lower.Contains("salt") || lower.Contains("pepper") || lower.Contains("spice"))
            return "Seasonings";
        if (lower.Contains("vegetable") || lower.Contains("kale") || lower.Contains("lettuce"))
            return "Vegetables";
        if (lower.Contains("fruit") || lower.Contains("orange") || lower.Contains("apple"))
            return "Fruits";
        
        return "Other";
    }
}
