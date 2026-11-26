namespace DishAnalyzer.Models;

/// <summary>
/// Represents the analysis result from the Edamam Vision API for a single dish/frame.
/// </summary>
public class DishAnalysisResult
{
    /// <summary>
    /// Label/name of the detected dish (from Edamam)
    /// </summary>
    public string DishLabel { get; set; } = string.Empty;

    /// <summary>
    /// Total weight of the dish in grams
    /// </summary>
    public double TotalWeight { get; set; }

    /// <summary>
    /// Total calories
    /// </summary>
    public double Calories { get; set; }

    /// <summary>
    /// List of detected ingredients with their weights
    /// </summary>
    public List<IngredientInfo> Ingredients { get; set; } = new();

    /// <summary>
    /// Diet labels (e.g., BALANCED, HIGH_PROTEIN)
    /// </summary>
    public List<string> DietLabels { get; set; } = new();

    /// <summary>
    /// Health labels (e.g., GLUTEN_FREE, LOW_FAT)
    /// </summary>
    public List<string> HealthLabels { get; set; } = new();

    /// <summary>
    /// Cuisine type detected
    /// </summary>
    public List<string> CuisineTypes { get; set; } = new();

    /// <summary>
    /// Meal type detected
    /// </summary>
    public List<string> MealTypes { get; set; } = new();

    /// <summary>
    /// Any problems detected during analysis
    /// </summary>
    public List<string> Problems { get; set; } = new();
}
