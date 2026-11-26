using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using DishAnalyzer.Models;

namespace DishAnalyzer.Services;

/// <summary>
/// Service responsible for calling the Edamam Food Nutrition Vision API.
/// Endpoint: POST /api/vision/v1/nutrients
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

    public EdamamVisionService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<EdamamVisionService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;

        _appId = configuration["Edamam:AppId"] ?? "YOUR_APP_ID";
        _appKey = configuration["Edamam:AppKey"] ?? "YOUR_APP_KEY";
    }

    public async Task<DishAnalysisResult> AnalyzeImageAsync(string imagePath)
    {
        if (!File.Exists(imagePath))
        {
            throw new FileNotFoundException($"Image file not found: {imagePath}");
        }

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
                _logger.LogError("Edamam API error: {StatusCode} - {Content}",
                    response.StatusCode, responseContent);
                throw new HttpRequestException(
                    $"Edamam API returned {response.StatusCode}: {responseContent}");
            }

            return ParseVisionResponse(responseContent);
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
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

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

        // Ingredients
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
    }
}
