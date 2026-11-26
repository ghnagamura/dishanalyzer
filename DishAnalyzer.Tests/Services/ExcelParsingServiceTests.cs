using DishAnalyzer.Models;
using DishAnalyzer.Services;
using FluentAssertions;
using Xunit;

namespace DishAnalyzer.Tests.Services;

public class ExcelParsingServiceTests
{
    private readonly ExcelParsingService _sut;

    public ExcelParsingServiceTests()
    {
        _sut = new ExcelParsingService();
    }

    [Fact]
    public async Task ParseTransactionsAsync_WithValidXlsxFile_ReturnsTransactions()
    {
        // Arrange - Create a test Excel file
        var tempFile = Path.Combine(Path.GetTempPath(), $"test_transactions_{Guid.NewGuid()}.xlsx");

        try
        {
            CreateTestExcelFile(tempFile, new[]
            {
                ("0042", "12:34:56"),
                ("0043", "12:36:12"),
                ("0044", "12:38:45")
            });

            // Act
            var result = await _sut.ParseTransactionsAsync(tempFile);

            // Assert
            result.Should().HaveCount(3);
            result[0].CardNumber.Should().Be("0042");
            result[0].Timestamp.Should().Be(new TimeSpan(12, 34, 56));
            result[1].CardNumber.Should().Be("0043");
            result[1].Timestamp.Should().Be(new TimeSpan(12, 36, 12));
            result[2].CardNumber.Should().Be("0044");
            result[2].Timestamp.Should().Be(new TimeSpan(12, 38, 45));
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task ParseTransactionsAsync_WithNamedColumns_ReturnsTransactions()
    {
        // Arrange - Create a test Excel file with named columns
        var tempFile = Path.Combine(Path.GetTempPath(), $"test_named_{Guid.NewGuid()}.xlsx");

        try
        {
            CreateTestExcelFileWithHeaders(tempFile,
                new[] { "Número do Cartão", "Horário da Transação" },
                new[]
                {
                    ("0100", "08:15:30"),
                    ("0101", "08:20:00")
                });

            // Act
            var result = await _sut.ParseTransactionsAsync(tempFile);

            // Assert
            result.Should().HaveCount(2);
            result[0].CardNumber.Should().Be("0100");
            result[0].Timestamp.Should().Be(new TimeSpan(8, 15, 30));
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task ParseTransactionsAsync_WithEmptyFile_ThrowsException()
    {
        // Arrange - Create an empty Excel file (no data rows)
        var tempFile = Path.Combine(Path.GetTempPath(), $"test_empty_{Guid.NewGuid()}.xlsx");

        try
        {
            CreateTestExcelFileWithHeaders(tempFile,
                new[] { "Cartão", "Horário" },
                Array.Empty<(string, string)>());

            // Act
            var act = () => _sut.ParseTransactionsAsync(tempFile);

            // Assert
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*No valid transaction records*");
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task ParseTransactionsAsync_WithNonExistentFile_ThrowsException()
    {
        // Arrange
        var nonExistentPath = Path.Combine(Path.GetTempPath(), "nonexistent_file.xlsx");

        // Act
        var act = () => _sut.ParseTransactionsAsync(nonExistentPath);

        // Assert
        await act.Should().ThrowAsync<FileNotFoundException>();
    }

    [Fact]
    public async Task ParseTransactionsAsync_WithTimeSpanValues_ReturnsCorrectTimestamps()
    {
        // Arrange - Create a file where time is stored as TimeSpan
        var tempFile = Path.Combine(Path.GetTempPath(), $"test_timespan_{Guid.NewGuid()}.xlsx");

        try
        {
            CreateTestExcelFileWithTimeSpanValues(tempFile, new[]
            {
                ("0050", new TimeSpan(14, 30, 0)),
                ("0051", new TimeSpan(15, 45, 30))
            });

            // Act
            var result = await _sut.ParseTransactionsAsync(tempFile);

            // Assert
            result.Should().HaveCount(2);
            result[0].Timestamp.Should().Be(new TimeSpan(14, 30, 0));
            result[1].Timestamp.Should().Be(new TimeSpan(15, 45, 30));
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    #region Helper Methods

    private void CreateTestExcelFile(string filePath, (string card, string time)[] data)
    {
        using var workbook = new ClosedXML.Excel.XLWorkbook();
        var ws = workbook.Worksheets.Add("Sheet1");

        // Headers
        ws.Cell(1, 1).Value = "Cartão";
        ws.Cell(1, 2).Value = "Horário";

        // Data
        for (int i = 0; i < data.Length; i++)
        {
            ws.Cell(i + 2, 1).Value = data[i].card;
            ws.Cell(i + 2, 2).Value = data[i].time;
        }

        workbook.SaveAs(filePath);
    }

    private void CreateTestExcelFileWithHeaders(string filePath, string[] headers, (string card, string time)[] data)
    {
        using var workbook = new ClosedXML.Excel.XLWorkbook();
        var ws = workbook.Worksheets.Add("Sheet1");

        // Headers
        for (int col = 0; col < headers.Length; col++)
        {
            ws.Cell(1, col + 1).Value = headers[col];
        }

        // Data
        for (int i = 0; i < data.Length; i++)
        {
            ws.Cell(i + 2, 1).Value = data[i].card;
            ws.Cell(i + 2, 2).Value = data[i].time;
        }

        workbook.SaveAs(filePath);
    }

    private void CreateTestExcelFileWithTimeSpanValues(string filePath, (string card, TimeSpan time)[] data)
    {
        using var workbook = new ClosedXML.Excel.XLWorkbook();
        var ws = workbook.Worksheets.Add("Sheet1");

        // Headers
        ws.Cell(1, 1).Value = "Cartão";
        ws.Cell(1, 2).Value = "Horário";

        // Data with TimeSpan values
        for (int i = 0; i < data.Length; i++)
        {
            ws.Cell(i + 2, 1).Value = data[i].card;
            ws.Cell(i + 2, 2).Value = data[i].time;
        }

        workbook.SaveAs(filePath);
    }

    #endregion
}
