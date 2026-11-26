namespace DishAnalyzer.Models;

/// <summary>
/// Represents a single ingredient detected in a dish, with its estimated weight.
/// </summary>
public class IngredientInfo
{
    /// <summary>
    /// Name/label of the ingredient
    /// </summary>
    public string Food { get; set; } = string.Empty;

    /// <summary>
    /// Edamam food ID
    /// </summary>
    public string FoodId { get; set; } = string.Empty;

    /// <summary>
    /// Estimated weight in grams
    /// </summary>
    public double Weight { get; set; }

    /// <summary>
    /// Quantity (number of measures)
    /// </summary>
    public double Quantity { get; set; }

    /// <summary>
    /// Measure unit (e.g., "cup", "gram", "tablespoon")
    /// </summary>
    public string Measure { get; set; } = string.Empty;

    /// <summary>
    /// Food category
    /// </summary>
    public string FoodCategory { get; set; } = string.Empty;

    /// <summary>
    /// Nutrients per ingredient (key = nutrient tag, value = nutrient details)
    /// </summary>
    public Dictionary<string, NutrientValue> Nutrients { get; set; } = new();
}

/// <summary>
/// Represents a nutrient value with label, quantity, and unit.
/// </summary>
public class NutrientValue
{
    public string Label { get; set; } = string.Empty;
    public double Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
}
