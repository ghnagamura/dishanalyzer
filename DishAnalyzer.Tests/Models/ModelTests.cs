using DishAnalyzer.Models;
using FluentAssertions;
using Xunit;

namespace DishAnalyzer.Tests.Models;

public class ModelTests
{
    [Fact]
    public void TransactionRecord_DefaultValues_AreCorrect()
    {
        // Arrange & Act
        var record = new TransactionRecord();

        // Assert
        record.CardNumber.Should().BeEmpty();
        record.Timestamp.Should().Be(TimeSpan.Zero);
        record.OriginalTimeString.Should().BeEmpty();
    }

    [Fact]
    public void FrameAnalysis_IsAnalyzed_WhenAnalysisResultIsNull_ReturnsFalse()
    {
        // Arrange
        var frame = new FrameAnalysis();

        // Assert
        frame.IsAnalyzed.Should().BeFalse();
    }

    [Fact]
    public void FrameAnalysis_IsAnalyzed_WhenAnalysisResultIsSet_ReturnsTrue()
    {
        // Arrange
        var frame = new FrameAnalysis
        {
            AnalysisResult = new DishAnalysisResult { DishLabel = "Test" }
        };

        // Assert
        frame.IsAnalyzed.Should().BeTrue();
    }

    [Fact]
    public void AnalysisSession_DefaultStatus_IsCreated()
    {
        // Arrange & Act
        var session = new AnalysisSession();

        // Assert
        session.Status.Should().Be(SessionStatus.Created);
        session.Transactions.Should().BeEmpty();
        session.Frames.Should().BeEmpty();
    }

    [Fact]
    public void DishAnalysisResult_DefaultValues_AreCorrect()
    {
        // Arrange & Act
        var result = new DishAnalysisResult();

        // Assert
        result.DishLabel.Should().BeEmpty();
        result.TotalWeight.Should().Be(0);
        result.Calories.Should().Be(0);
        result.Ingredients.Should().BeEmpty();
        result.DietLabels.Should().BeEmpty();
        result.HealthLabels.Should().BeEmpty();
        result.Problems.Should().BeEmpty();
    }

    [Fact]
    public void IngredientInfo_DefaultValues_AreCorrect()
    {
        // Arrange & Act
        var ingredient = new IngredientInfo();

        // Assert
        ingredient.Food.Should().BeEmpty();
        ingredient.FoodId.Should().BeEmpty();
        ingredient.Weight.Should().Be(0);
        ingredient.Quantity.Should().Be(0);
        ingredient.Measure.Should().BeEmpty();
        ingredient.FoodCategory.Should().BeEmpty();
        ingredient.Nutrients.Should().BeEmpty();
    }

    [Fact]
    public void OverallSummary_DefaultValues_AreCorrect()
    {
        // Arrange & Act
        var summary = new OverallSummary();

        // Assert
        summary.TotalDishes.Should().Be(0);
        summary.GrandTotalWeight.Should().Be(0);
        summary.GrandTotalCalories.Should().Be(0);
        summary.AggregatedIngredients.Should().BeEmpty();
        summary.AggregatedNutrients.Should().BeEmpty();
    }

    [Fact]
    public void TransactionRecord_WithTimeSpan_StoresCorrectly()
    {
        // Arrange & Act
        var record = new TransactionRecord
        {
            CardNumber = "0042",
            Timestamp = new TimeSpan(12, 34, 56),
            OriginalTimeString = "12:34:56"
        };

        // Assert
        record.CardNumber.Should().Be("0042");
        record.Timestamp.Hours.Should().Be(12);
        record.Timestamp.Minutes.Should().Be(34);
        record.Timestamp.Seconds.Should().Be(56);
    }

    [Fact]
    public void SessionStatus_HasAllExpectedValues()
    {
        // Assert
        Enum.GetValues<SessionStatus>().Should().HaveCount(7);
        Enum.IsDefined(SessionStatus.Created).Should().BeTrue();
        Enum.IsDefined(SessionStatus.FilesUploaded).Should().BeTrue();
        Enum.IsDefined(SessionStatus.TransactionsParsed).Should().BeTrue();
        Enum.IsDefined(SessionStatus.FramesExtracted).Should().BeTrue();
        Enum.IsDefined(SessionStatus.Analyzing).Should().BeTrue();
        Enum.IsDefined(SessionStatus.Completed).Should().BeTrue();
        Enum.IsDefined(SessionStatus.Error).Should().BeTrue();
    }
}
