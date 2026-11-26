using DishAnalyzer.Models;
using DishAnalyzer.Services;
using FluentAssertions;
using Xunit;

namespace DishAnalyzer.Tests.Services;

public class ReportGenerationServiceTests
{
    private readonly ReportGenerationService _sut;

    public ReportGenerationServiceTests()
    {
        _sut = new ReportGenerationService();
    }

    [Fact]
    public void GenerateHtmlReport_WithValidSession_ReturnsHtml()
    {
        // Arrange
        var session = CreateTestSession();

        // Act
        var html = _sut.GenerateHtmlReport(session);

        // Assert
        html.Should().NotBeNullOrEmpty();
        html.Should().Contain("<!DOCTYPE html>");
        html.Should().Contain("Relatório de Análise de Pratos");
        html.Should().Contain("0042");
        html.Should().Contain("0043");
        html.Should().Contain("Chicken breast");
        html.Should().Contain("White rice");
    }

    [Fact]
    public void GenerateHtmlReport_IncludesCardNumbers()
    {
        // Arrange
        var session = CreateTestSession();

        // Act
        var html = _sut.GenerateHtmlReport(session);

        // Assert
        html.Should().Contain("Comanda #0042");
        html.Should().Contain("Comanda #0043");
    }

    [Fact]
    public void GenerateHtmlReport_IncludesOverallSummary()
    {
        // Arrange
        var session = CreateTestSession();

        // Act
        var html = _sut.GenerateHtmlReport(session);

        // Assert
        html.Should().Contain("Pratos Analisados");
        html.Should().Contain("Peso Total");
        html.Should().Contain("Calorias Totais");
    }

    [Fact]
    public void GenerateHtmlReport_IncludesAggregatedIngredients()
    {
        // Arrange
        var session = CreateTestSession();

        // Act
        var html = _sut.GenerateHtmlReport(session);

        // Assert
        html.Should().Contain("Ingredientes Consolidados");
        html.Should().Contain("Chicken breast");
        html.Should().Contain("White rice");
    }

    // SECURITY TEST: XSS Prevention
    [Fact]
    public void GenerateHtmlReport_EncodesHtmlInData_XssPrevention()
    {
        // Arrange - data with XSS payload
        var session = CreateTestSession();
        session.VideoFileName = "<script>alert('xss')</script>.mp4";
        session.Frames[0].AnalysisResult!.DishLabel = "<img src=x onerror=alert(1)>";
        session.Frames[0].AnalysisResult.Ingredients[0].Food = "<div onclick=alert(1)>Rice</div>";

        // Act
        var html = _sut.GenerateHtmlReport(session);

        // Assert - dangerous characters must be encoded
        html.Should().NotContain("<script>");
        html.Should().NotContain("onerror=");
        html.Should().NotContain("onclick=");
        html.Should().Contain("&lt;script&gt;");
        html.Should().Contain("&lt;img");
        html.Should().Contain("&lt;div");
    }

    [Fact]
    public void GenerateHtmlReport_EncodesSpecialCharacters()
    {
        // Arrange
        var session = CreateTestSession();
        session.Frames[0].CardNumber = "0042&special";
        session.Frames[0].AnalysisResult!.DishLabel = "Chicken \"deluxe\" <special>";

        // Act
        var html = _sut.GenerateHtmlReport(session);

        // Assert
        html.Should().Contain("0042&amp;special");
        html.Should().Contain("&quot;deluxe&quot;");
        html.Should().Contain("&lt;special&gt;");
    }

    [Fact]
    public void GenerateExcelReport_WithValidSession_CreatesFile()
    {
        // Arrange
        var session = CreateTestSession();
        var outputPath = Path.Combine(Path.GetTempPath(), $"test_report_{Guid.NewGuid()}.xlsx");

        try
        {
            // Act
            _sut.GenerateExcelReport(session, outputPath);

            // Assert
            File.Exists(outputPath).Should().BeTrue();
            new FileInfo(outputPath).Length.Should().BeGreaterThan(0);
        }
        finally
        {
            if (File.Exists(outputPath))
                File.Delete(outputPath);
        }
    }

    [Fact]
    public void GenerateExcelReport_CreatesMultipleSheets()
    {
        // Arrange
        var session = CreateTestSession();
        var outputPath = Path.Combine(Path.GetTempPath(), $"test_sheets_{Guid.NewGuid()}.xlsx");

        try
        {
            // Act
            _sut.GenerateExcelReport(session, outputPath);

            // Assert
            using var workbook = new ClosedXML.Excel.XLWorkbook(outputPath);
            workbook.Worksheets.Count.Should().Be(3);
            workbook.Worksheets.Select(ws => ws.Name).Should().Contain("Resumo");
            workbook.Worksheets.Select(ws => ws.Name).Should().Contain("Detalhamento por Prato");
            workbook.Worksheets.Select(ws => ws.Name).Should().Contain("Transações Softcom");
        }
        finally
        {
            if (File.Exists(outputPath))
                File.Delete(outputPath);
        }
    }

    [Fact]
    public void GenerateExcelReport_SummarySheet_ContainsCorrectData()
    {
        // Arrange
        var session = CreateTestSession();
        var outputPath = Path.Combine(Path.GetTempPath(), $"test_summary_{Guid.NewGuid()}.xlsx");

        try
        {
            // Act
            _sut.GenerateExcelReport(session, outputPath);

            // Assert
            using var workbook = new ClosedXML.Excel.XLWorkbook(outputPath);
            var summarySheet = workbook.Worksheets.Worksheet("Resumo");

            summarySheet.Cell(3, 2).Value.ToString().Should().Contain("test_video.mp4");
            summarySheet.Cell(8, 2).Value.ToString().Should().Be("2"); // Total dishes
        }
        finally
        {
            if (File.Exists(outputPath))
                File.Delete(outputPath);
        }
    }

    [Fact]
    public void GenerateExcelReport_DetailSheet_ContainsCardNumbers()
    {
        // Arrange
        var session = CreateTestSession();
        var outputPath = Path.Combine(Path.GetTempPath(), $"test_detail_{Guid.NewGuid()}.xlsx");

        try
        {
            // Act
            _sut.GenerateExcelReport(session, outputPath);

            // Assert
            using var workbook = new ClosedXML.Excel.XLWorkbook(outputPath);
            var detailSheet = workbook.Worksheets.Worksheet("Detalhamento por Prato");

            // Check that card numbers appear in the detail sheet
            var cardNumbers = new List<string>();
            int row = 2;
            var cellValue = detailSheet.Cell(row, 1).Value.ToString();
            while (!string.IsNullOrEmpty(cellValue))
            {
                cardNumbers.Add(cellValue);
                row++;
                cellValue = detailSheet.Cell(row, 1).Value.ToString();
            }

            cardNumbers.Should().Contain("0042");
            cardNumbers.Should().Contain("0043");
        }
        finally
        {
            if (File.Exists(outputPath))
                File.Delete(outputPath);
        }
    }

    // SECURITY TEST: CSV Injection Prevention
    [Fact]
    public void GenerateExcelReport_PreventsCsvInjection()
    {
        // Arrange - data with formula injection attempts
        var session = CreateTestSession();
        session.Frames[0].AnalysisResult!.Ingredients[0].Food = "=CMD|'/C calc'!A0";
        session.Frames[0].AnalysisResult.Ingredients.Add(new IngredientInfo
        {
            Food = "+SUM(A1:A10)",
            Weight = 50,
            Quantity = 1,
            Measure = "cup",
            FoodCategory = "test"
        });
        session.Frames[0].AnalysisResult.Ingredients.Add(new IngredientInfo
        {
            Food = "@SUM(A1:A10)",
            Weight = 30,
            Quantity = 1,
            Measure = "cup",
            FoodCategory = "test"
        });

        var outputPath = Path.Combine(Path.GetTempPath(), $"test_csv_injection_{Guid.NewGuid()}.xlsx");

        try
        {
            // Act
            _sut.GenerateExcelReport(session, outputPath);

            // Assert - dangerous values should be prefixed with single quote
            using var workbook = new ClosedXML.Excel.XLWorkbook(outputPath);
            var detailSheet = workbook.Worksheets.Worksheet("Detalhamento por Prato");

            var foodValues = new List<string>();
            int row = 2;
            var cellValue = detailSheet.Cell(row, 4).Value.ToString();
            while (!string.IsNullOrEmpty(cellValue))
            {
                foodValues.Add(cellValue);
                row++;
                cellValue = detailSheet.Cell(row, 4).Value.ToString();
            }

            foodValues.Should().Contain(v => v.StartsWith("'=CMD"));
            foodValues.Should().Contain(v => v.StartsWith("'+SUM"));
            foodValues.Should().Contain(v => v.StartsWith("'@SUM"));
        }
        finally
        {
            if (File.Exists(outputPath))
                File.Delete(outputPath);
        }
    }

    [Fact]
    public void OverallSummary_CalculatesCorrectly()
    {
        // Arrange
        var session = CreateTestSession();

        // Act
        _sut.GenerateHtmlReport(session); // This triggers CalculateOverallSummary

        // Assert
        session.OverallSummary.Should().NotBeNull();
        session.OverallSummary!.TotalDishes.Should().Be(2);
        session.OverallSummary.GrandTotalWeight.Should().Be(550); // 350 + 200
        session.OverallSummary.GrandTotalCalories.Should().Be(650); // 450 + 200
        session.OverallSummary.AggregatedIngredients.Should().ContainKey("Chicken breast");
        session.OverallSummary.AggregatedIngredients["Chicken breast"].Should().Be(150);
        session.OverallSummary.AggregatedIngredients["White rice"].Should().Be(200);
        session.OverallSummary.AggregatedIngredients["Beans"].Should().Be(200);
    }

    #region Helper Methods

    private AnalysisSession CreateTestSession()
    {
        return new AnalysisSession
        {
            Id = "test-session",
            VideoFileName = "test_video.mp4",
            ExcelFileName = "test_softcom.xlsx",
            CreatedAt = DateTime.Now,
            Status = SessionStatus.Completed,
            Transactions = new List<TransactionRecord>
            {
                new() { CardNumber = "0042", Timestamp = new TimeSpan(12, 34, 56) },
                new() { CardNumber = "0043", Timestamp = new TimeSpan(12, 36, 12) }
            },
            Frames = new List<FrameAnalysis>
            {
                new()
                {
                    CardNumber = "0042",
                    Timestamp = new TimeSpan(12, 34, 56),
                    FramePath = "/tmp/frame1.jpg",
                    AnalysisResult = new DishAnalysisResult
                    {
                        DishLabel = "Grilled Chicken with Rice",
                        TotalWeight = 350,
                        Calories = 450,
                        Ingredients = new List<IngredientInfo>
                        {
                            new() { Food = "Chicken breast", Weight = 150, Quantity = 1, Measure = "piece", FoodCategory = "meats" },
                            new() { Food = "White rice", Weight = 200, Quantity = 1, Measure = "cup", FoodCategory = "grains" }
                        }
                    }
                },
                new()
                {
                    CardNumber = "0043",
                    Timestamp = new TimeSpan(12, 36, 12),
                    FramePath = "/tmp/frame2.jpg",
                    AnalysisResult = new DishAnalysisResult
                    {
                        DishLabel = "Bean Bowl",
                        TotalWeight = 200,
                        Calories = 200,
                        Ingredients = new List<IngredientInfo>
                        {
                            new() { Food = "Beans", Weight = 200, Quantity = 1, Measure = "cup", FoodCategory = "beans" }
                        }
                    }
                }
            }
        };
    }

    #endregion
}
