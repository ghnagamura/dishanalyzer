namespace DishAnalyzer.Models;

/// <summary>
/// Represents a transaction record from the Softcom Excel file.
/// Contains the card number (cartão de comanda) and the transaction time.
/// </summary>
public class TransactionRecord
{
    /// <summary>
    /// The card number (número do cartão de comanda) from Softcom
    /// </summary>
    public string CardNumber { get; set; } = string.Empty;

    /// <summary>
    /// The transaction timestamp in HH:MM:SS format
    /// </summary>
    public TimeSpan Timestamp { get; set; }

    /// <summary>
    /// Original time string from the Excel file (for display purposes)
    /// </summary>
    public string OriginalTimeString { get; set; } = string.Empty;
}
