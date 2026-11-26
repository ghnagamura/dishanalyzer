using System.Data;
using DishAnalyzer.Models;
using ExcelDataReader;

namespace DishAnalyzer.Services;

/// <summary>
/// Service responsible for parsing the Softcom Excel file containing
/// transaction records (card number + timestamp).
/// </summary>
public interface IExcelParsingService
{
    /// <summary>
    /// Parses the Excel file and returns a list of transaction records.
    /// </summary>
    /// <param name="filePath">Path to the Excel file</param>
    /// <returns>List of transaction records</returns>
    Task<List<TransactionRecord>> ParseTransactionsAsync(string filePath);
}

public class ExcelParsingService : IExcelParsingService
{
    public Task<List<TransactionRecord>> ParseTransactionsAsync(string filePath)
    {
        // Register encoding provider for ExcelDataReader
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

        var transactions = new List<TransactionRecord>();

        using var stream = File.Open(filePath, FileMode.Open, FileAccess.Read);
        using var reader = ExcelReaderFactory.CreateReader(stream);

        // Read the first sheet
        var result = reader.AsDataSet(new ExcelDataSetConfiguration
        {
            ConfigureDataTable = _ => new ExcelDataTableConfiguration
            {
                UseHeaderRow = true
            }
        });

        if (result.Tables.Count == 0)
        {
            throw new InvalidOperationException("The Excel file contains no data sheets.");
        }

        var table = result.Tables[0];

        // Try to identify columns by header names
        var cardColumnIndex = -1;
        var timeColumnIndex = -1;

        for (int col = 0; col < table.Columns.Count; col++)
        {
            var headerName = table.Columns[col].ToString()?.ToLower().Trim() ?? "";

            // Look for card number column (various possible names from Softcom)
            if (headerName.Contains("cartão") || headerName.Contains("cartao") ||
                headerName.Contains("comanda") || headerName.Contains("card") ||
                headerName.Contains("número") || headerName.Contains("numero") ||
                headerName.Contains("nro"))
            {
                cardColumnIndex = col;
            }

            // Look for time column
            if (headerName.Contains("horário") || headerName.Contains("horario") ||
                headerName.Contains("hora") || headerName.Contains("time") ||
                headerName.Contains("transação") || headerName.Contains("transacao"))
            {
                timeColumnIndex = col;
            }
        }

        // If columns not found by name, assume first column = card, second column = time
        if (cardColumnIndex == -1 && table.Columns.Count >= 1)
            cardColumnIndex = 0;
        if (timeColumnIndex == -1 && table.Columns.Count >= 2)
            timeColumnIndex = 1;

        if (cardColumnIndex == -1 || timeColumnIndex == -1)
        {
            throw new InvalidOperationException(
                "Could not identify the card number and time columns in the Excel file. " +
                "Expected columns with headers containing 'cartão/comanda' and 'horário/hora'.");
        }

        // Read data rows
        for (int row = 0; row < table.Rows.Count; row++)
        {
            var cardValue = table.Rows[row][cardColumnIndex]?.ToString()?.Trim();
            var timeValue = table.Rows[row][timeColumnIndex];

            if (string.IsNullOrWhiteSpace(cardValue) || timeValue == null)
                continue;

            var timeSpan = ParseTimeValue(timeValue);
            if (timeSpan == null)
                continue;

            transactions.Add(new TransactionRecord
            {
                CardNumber = cardValue,
                Timestamp = timeSpan.Value,
                OriginalTimeString = timeValue.ToString() ?? ""
            });
        }

        if (transactions.Count == 0)
        {
            throw new InvalidOperationException("No valid transaction records found in the Excel file.");
        }

        return Task.FromResult(transactions);
    }

    /// <summary>
    /// Parses a time value from Excel which could be a TimeSpan, DateTime, or string.
    /// </summary>
    private TimeSpan? ParseTimeValue(object timeValue)
    {
        // Handle TimeSpan directly (Excel time format)
        if (timeValue is TimeSpan ts)
            return ts;

        // Handle DateTime (Excel might store time as DateTime)
        if (timeValue is DateTime dt)
            return dt.TimeOfDay;

        // Handle string format (HH:MM:SS or H:MM:SS)
        if (timeValue is string timeStr)
        {
            if (TimeSpan.TryParse(timeStr, out var parsed))
                return parsed;

            // Try other common formats
            string[] formats = { "HH:mm:ss", "H:mm:ss", "HH:mm", "H:mm" };
            foreach (var format in formats)
            {
                if (TimeSpan.TryParseExact(timeStr, format, null, out var parsedExact))
                    return parsedExact;
            }
        }

        // Handle double (OLE Automation date fraction)
        if (timeValue is double dbl && dbl > 0 && dbl < 1)
        {
            return TimeSpan.FromDays(dbl);
        }

        return null;
    }
}
