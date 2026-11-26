using DishAnalyzer.Models;
using DishAnalyzer.Services;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using System.Net;
using System.Text.Json;
using Xunit;

namespace DishAnalyzer.Tests.Services;

public class EdamamVisionServiceTests
{
    private readonly Mock<ILogger<EdamamVisionService>> _loggerMock;
    private readonly Mock<HttpMessageHandler> _httpHandlerMock;
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public EdamamVisionServiceTests()
    {
        _loggerMock = new Mock<ILogger<EdamamVisionService>>();
        _httpHandlerMock = new Mock<HttpMessageHandler>();
        _httpClient = new HttpClient(_httpHandlerMock.Object);

        var inMemorySettings = new Dictionary<string, string?>
        {
            { "Edamam:AppId", "test_app_id" },
            { "Edamam:AppKey", "test_app_key" }
        };
        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();
    }

    [Fact]
    public async Task AnalyzeImageAsync_WithValidResponse_ReturnsDishAnalysisResult()
    {
        // Arrange
        var apiResponse = CreateMockApiResponse();
        SetupHttpHandler(apiResponse, HttpStatusCode.OK);

        var sut = new EdamamVisionService(_httpClient, _configuration, _loggerMock.Object);

        // Create a temporary test image
        var tempFile = Path.GetTempFileName() + ".jpg";
        await File.WriteAllBytesAsync(tempFile, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }); // JPEG header

        try
        {
            // Act
            var result = await sut.AnalyzeImageAsync(tempFile);

            // Assert
            result.Should().NotBeNull();
            result.DishLabel.Should().Be("Grilled Chicken with Rice");
            result.TotalWeight.Should().Be(350);
            result.Calories.Should().Be(450);
            result.Ingredients.Should().HaveCount(2);
            result.Ingredients[0].Food.Should().Be("Chicken breast");
            result.Ingredients[0].Weight.Should().Be(150);
            result.Ingredients[1].Food.Should().Be("White rice");
            result.Ingredients[1].Weight.Should().Be(200);
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task AnalyzeImageAsync_WithFileNotFound_ThrowsFileNotFoundException()
    {
        // Arrange
        var sut = new EdamamVisionService(_httpClient, _configuration, _loggerMock.Object);
        var nonExistentFile = Path.Combine(Path.GetTempPath(), "nonexistent.jpg");

        // Act
        var act = () => sut.AnalyzeImageAsync(nonExistentFile);

        // Assert
        await act.Should().ThrowAsync<FileNotFoundException>();
    }

    [Fact]
    public async Task AnalyzeImageAsync_WithApiError_ThrowsHttpRequestException()
    {
        // Arrange
        SetupHttpHandler("{\"message\":\"Invalid API key\"}", HttpStatusCode.Unauthorized);
        var sut = new EdamamVisionService(_httpClient, _configuration, _loggerMock.Object);

        var tempFile = Path.GetTempFileName() + ".jpg";
        await File.WriteAllBytesAsync(tempFile, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });

        try
        {
            // Act
            var act = () => sut.AnalyzeImageAsync(tempFile);

            // Assert - error message should not expose raw API response
            await act.Should().ThrowAsync<HttpRequestException>()
                .WithMessage("*401*");
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    // SECURITY TEST: Error messages should not expose raw API response content
    [Fact]
    public async Task AnalyzeImageAsync_WithApiError_DoesNotExposeRawResponse()
    {
        // Arrange
        var sensitiveContent = "Internal server error with secret_key=abc123 and user_data=private";
        SetupHttpHandler(sensitiveContent, HttpStatusCode.InternalServerError);
        var sut = new EdamamVisionService(_httpClient, _configuration, _loggerMock.Object);

        var tempFile = Path.GetTempFileName() + ".jpg";
        await File.WriteAllBytesAsync(tempFile, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });

        try
        {
            // Act
            var act = () => sut.AnalyzeImageAsync(tempFile);

            // Assert - exception message should not contain raw response
            var exception = await act.Should().ThrowAsync<HttpRequestException>();
            exception.Which.Message.Should().NotContain("secret_key");
            exception.Which.Message.Should().NotContain("user_data");
            exception.Which.Message.Should().Contain("500");
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task AnalyzeImageAsync_WithDietAndHealthLabels_ParsesCorrectly()
    {
        // Arrange
        var apiResponse = CreateMockApiResponseWithLabels();
        SetupHttpHandler(apiResponse, HttpStatusCode.OK);

        var sut = new EdamamVisionService(_httpClient, _configuration, _loggerMock.Object);

        var tempFile = Path.GetTempFileName() + ".jpg";
        await File.WriteAllBytesAsync(tempFile, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });

        try
        {
            // Act
            var result = await sut.AnalyzeImageAsync(tempFile);

            // Assert
            result.DietLabels.Should().Contain("HIGH_PROTEIN");
            result.HealthLabels.Should().Contain("GLUTEN_FREE");
            result.CuisineTypes.Should().Contain("Brazilian");
            result.MealTypes.Should().Contain("Lunch");
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task AnalyzeImageAsync_WithProblems_IncludesProblemsInResult()
    {
        // Arrange
        var apiResponse = CreateMockApiResponseWithProblems();
        SetupHttpHandler(apiResponse, HttpStatusCode.OK);

        var sut = new EdamamVisionService(_httpClient, _configuration, _loggerMock.Object);

        var tempFile = Path.GetTempFileName() + ".jpg";
        await File.WriteAllBytesAsync(tempFile, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });

        try
        {
            // Act
            var result = await sut.AnalyzeImageAsync(tempFile);

            // Assert
            result.Problems.Should().NotBeEmpty();
            result.Problems.Should().Contain(p => p.Contains("LOW_CONFIDENCE"));
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task AnalyzeImageAsync_WithIngredientLines_ParsesCorrectly()
    {
        // Arrange
        var apiResponse = CreateMockApiResponseWithIngredientLines();
        SetupHttpHandler(apiResponse, HttpStatusCode.OK);

        var sut = new EdamamVisionService(_httpClient, _configuration, _loggerMock.Object);

        var tempFile = Path.GetTempFileName() + ".jpg";
        await File.WriteAllBytesAsync(tempFile, new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });

        try
        {
            // Act
            var result = await sut.AnalyzeImageAsync(tempFile);

            // Assert
            result.Ingredients.Should().HaveCount(3);
            
            // First ingredient: "180 g (1 cup) Black Beans"
            result.Ingredients[0].Food.Should().Be("Black Beans");
            result.Ingredients[0].Weight.Should().Be(180);
            result.Ingredients[0].Quantity.Should().Be(1);
            result.Ingredients[0].Measure.Should().Be("cup");
            result.Ingredients[0].FoodCategory.Should().Be("Legumes");
            
            // Second ingredient: "150 g (0.75 cup) White Rice"
            result.Ingredients[1].Food.Should().Be("White Rice");
            result.Ingredients[1].Weight.Should().Be(150);
            result.Ingredients[1].Quantity.Should().Be(0.75);
            result.Ingredients[1].Measure.Should().Be("cup");
            result.Ingredients[1].FoodCategory.Should().Be("Grains");
            
            // Third ingredient: "120 g (3 slices) Pork Belly"
            result.Ingredients[2].Food.Should().Be("Pork Belly");
            result.Ingredients[2].Weight.Should().Be(120);
            result.Ingredients[2].Quantity.Should().Be(3);
            result.Ingredients[2].Measure.Should().Be("slices");
            result.Ingredients[2].FoodCategory.Should().Be("Meats");
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    #region Helper Methods

    private void SetupHttpHandler(string responseContent, HttpStatusCode statusCode)
    {
        _httpHandlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = statusCode,
                Content = new StringContent(responseContent)
            });
    }

    private string CreateMockApiResponse()
    {
        var response = new
        {
            combined = new
            {
                recipe = new
                {
                    label = "Grilled Chicken with Rice",
                    totalWeight = 350.0,
                    calories = 450.0,
                    dietLabels = new[] { "HIGH_PROTEIN" },
                    healthLabels = new string[] { },
                    cuisineType = new string[] { },
                    mealType = new string[] { },
                    ingredients = new[]
                    {
                        new
                        {
                            food = "Chicken breast",
                            foodId = "food_abc123",
                            weight = 150.0,
                            quantity = 1.0,
                            measure = "piece",
                            foodCategory = "meats",
                            nutrients = new { }
                        },
                        new
                        {
                            food = "White rice",
                            foodId = "food_def456",
                            weight = 200.0,
                            quantity = 1.0,
                            measure = "cup",
                            foodCategory = "grains",
                            nutrients = new { }
                        }
                    }
                }
            },
            dishes = new object[] { }
        };

        return JsonSerializer.Serialize(response);
    }

    private string CreateMockApiResponseWithLabels()
    {
        var response = new
        {
            combined = new
            {
                recipe = new
                {
                    label = "Feijoada",
                    totalWeight = 500.0,
                    calories = 650.0,
                    dietLabels = new[] { "HIGH_PROTEIN", "HIGH_FIBER" },
                    healthLabels = new[] { "GLUTEN_FREE" },
                    cuisineType = new[] { "Brazilian" },
                    mealType = new[] { "Lunch" },
                    ingredients = new[]
                    {
                        new
                        {
                            food = "Black beans",
                            foodId = "food_bb123",
                            weight = 200.0,
                            quantity = 1.0,
                            measure = "cup",
                            foodCategory = "beans",
                            nutrients = new { }
                        }
                    }
                }
            },
            dishes = new object[] { }
        };

        return JsonSerializer.Serialize(response);
    }

    private string CreateMockApiResponseWithProblems()
    {
        var response = new
        {
            combined = new
            {
                recipe = new
                {
                    label = "Unknown Dish",
                    totalWeight = 100.0,
                    calories = 50.0,
                    dietLabels = new string[] { },
                    healthLabels = new string[] { },
                    cuisineType = new string[] { },
                    mealType = new string[] { },
                    ingredients = new object[] { }
                }
            },
            dishes = new[]
            {
                new
                {
                    recipe = new
                    {
                        label = "Unknown Dish",
                        totalWeight = 100.0,
                        calories = 50.0,
                        dietLabels = new string[] { },
                        healthLabels = new string[] { },
                        cuisineType = new string[] { },
                        mealType = new string[] { },
                        ingredients = new object[] { }
                    },
                    problems = new[]
                    {
                        new { code = "LOW_CONFIDENCE", location = "line 1" }
                    }
                }
            }
        };

        return JsonSerializer.Serialize(response);
    }

    private string CreateMockApiResponseWithIngredientLines()
    {
        var response = new
        {
            combined = new
            {
                recipe = new
                {
                    label = "Brazilian Feijoada",
                    totalWeight = 450.0,
                    calories = 680.0,
                    dietLabels = new[] { "HIGH_PROTEIN" },
                    healthLabels = new[] { "GLUTEN_FREE" },
                    cuisineType = new[] { "Brazilian" },
                    mealType = new[] { "Lunch" },
                    ingredientLines = new[]
                    {
                        "180 g (1 cup) Black Beans",
                        "150 g (0.75 cup) White Rice",
                        "120 g (3 slices) Pork Belly"
                    }
                }
            },
            dishes = new object[] { }
        };

        return JsonSerializer.Serialize(response);
    }

    #endregion
}
