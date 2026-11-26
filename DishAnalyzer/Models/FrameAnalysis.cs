namespace DishAnalyzer.Models;

/// <summary>
/// Represents a single frame extracted from the video, linked to a transaction.
/// </summary>
public class FrameAnalysis
{
    /// <summary>
    /// Unique identifier for this frame analysis
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// The card number associated with this frame
    /// </summary>
    public string CardNumber { get; set; } = string.Empty;

    /// <summary>
    /// The timestamp from which this frame was extracted
    /// </summary>
    public TimeSpan Timestamp { get; set; }

    /// <summary>
    /// Local file path to the extracted frame image
    /// </summary>
    public string FramePath { get; set; } = string.Empty;

    /// <summary>
    /// The analysis result from Edamam API (null if not yet analyzed)
    /// </summary>
    public DishAnalysisResult? AnalysisResult { get; set; }

    /// <summary>
    /// Whether this frame has been successfully analyzed
    /// </summary>
    public bool IsAnalyzed => AnalysisResult != null;

    /// <summary>
    /// Error message if analysis failed
    /// </summary>
    public string? ErrorMessage { get; set; }
}
