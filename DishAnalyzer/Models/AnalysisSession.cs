namespace DishAnalyzer.Models;

/// <summary>
/// Represents a complete analysis session: video + transactions + frames + results.
/// </summary>
public class AnalysisSession
{
    /// <summary>
    /// Unique session identifier
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// Original video file name
    /// </summary>
    public string VideoFileName { get; set; } = string.Empty;

    /// <summary>
    /// Original Excel file name (from Softcom)
    /// </summary>
    public string ExcelFileName { get; set; } = string.Empty;

    /// <summary>
    /// Local path to the uploaded video
    /// </summary>
    public string VideoPath { get; set; } = string.Empty;

    /// <summary>
    /// Transaction records parsed from the Excel file
    /// </summary>
    public List<TransactionRecord> Transactions { get; set; } = new();

    /// <summary>
    /// Frame analyses (one per transaction)
    /// </summary>
    public List<FrameAnalysis> Frames { get; set; } = new();

    /// <summary>
    /// When the session was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// Current status of the session
    /// </summary>
    public SessionStatus Status { get; set; } = SessionStatus.Created;

    /// <summary>
    /// Working directory for this session (frames stored here)
    /// </summary>
    public string WorkingDirectory { get; set; } = string.Empty;

    /// <summary>
    /// Overall summary across all dishes
    /// </summary>
    public OverallSummary? OverallSummary { get; set; }

    /// <summary>
    /// Error message if something went wrong
    /// </summary>
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Summary of all dishes combined.
/// </summary>
public class OverallSummary
{
    /// <summary>
    /// Total number of dishes analyzed
    /// </summary>
    public int TotalDishes { get; set; }

    /// <summary>
    /// Grand total weight across all dishes (grams)
    /// </summary>
    public double GrandTotalWeight { get; set; }

    /// <summary>
    /// Grand total calories across all dishes
    /// </summary>
    public double GrandTotalCalories { get; set; }

    /// <summary>
    /// Aggregated ingredients across all dishes (ingredient name -> total weight)
    /// </summary>
    public Dictionary<string, double> AggregatedIngredients { get; set; } = new();

    /// <summary>
    /// Aggregated nutrients across all dishes
    /// </summary>
    public Dictionary<string, NutrientValue> AggregatedNutrients { get; set; } = new();
}

/// <summary>
/// Status of the analysis session.
/// </summary>
public enum SessionStatus
{
    Created,
    FilesUploaded,
    TransactionsParsed,
    FramesExtracted,
    Analyzing,
    Completed,
    Error
}
