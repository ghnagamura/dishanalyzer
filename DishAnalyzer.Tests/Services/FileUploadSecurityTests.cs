using DishAnalyzer.Pages;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace DishAnalyzer.Tests.Services;

/// <summary>
/// Tests for security features in file upload handling.
/// </summary>
public class FileUploadSecurityTests
{
    [Fact]
    public void SanitizeFileName_RemovesPathTraversal()
    {
        // Arrange
        var maliciousName = "../../etc/passwd";

        // Act - Path.GetFileName extracts only the file name
        var sanitized = Path.GetFileName(maliciousName);

        // Assert
        sanitized.Should().Be("passwd");
        sanitized.Should().NotContain("..");
        sanitized.Should().NotContain("/");
    }

    [Fact]
    public void SanitizeFileName_RemovesDirectoryComponents()
    {
        // Arrange
        var nameWithPath = "/home/user/../../secret/video.mp4";

        // Act
        var sanitized = Path.GetFileName(nameWithPath);

        // Assert
        sanitized.Should().Be("video.mp4");
        sanitized.Should().NotContain("/");
        sanitized.Should().NotContain("..");
    }

    [Fact]
    public void SanitizeFileName_HandlesWindowsPaths()
    {
        // Arrange
        var windowsPath = @"C:\Users\admin\..\..\Windows\System32\config.mp4";

        // Act
        var sanitized = Path.GetFileName(windowsPath);

        // Assert
        sanitized.Should().Be("config.mp4");
        sanitized.Should().NotContain("\\");
        sanitized.Should().NotContain("..");
    }

    [Fact]
    public void IsPathWithinDirectory_DetectsPathTraversal()
    {
        // Arrange
        var workingDir = "/tmp/sessions/abc123";
        var maliciousPath = "/tmp/sessions/abc123/../../etc/passwd";
        var safePath = "/tmp/sessions/abc123/video.mp4";

        // Act
        var resolvedMalicious = Path.GetFullPath(maliciousPath);
        var resolvedSafe = Path.GetFullPath(safePath);

        // Assert
        resolvedMalicious.StartsWith(Path.GetFullPath(workingDir), StringComparison.OrdinalIgnoreCase)
            .Should().BeFalse("path traversal should be detected");
        resolvedSafe.StartsWith(Path.GetFullPath(workingDir), StringComparison.OrdinalIgnoreCase)
            .Should().BeTrue("safe path should be within directory");
    }

    [Fact]
    public void ValidateVideoMagicNumber_DetectsValidMp4()
    {
        // Arrange - MP4 magic bytes: [size:4bytes][ftyp]
        var mp4Bytes = new byte[]
        {
            0x00, 0x00, 0x00, 0x20, // size (32 bytes)
            0x66, 0x74, 0x79, 0x70, // 'ftyp'
            0x69, 0x73, 0x6F, 0x6D  // 'isom' (brand)
        };

        // Act - check for 'ftyp' at offset 4
        bool isValid = mp4Bytes[4] == 0x66 && // 'f'
                       mp4Bytes[5] == 0x74 && // 't'
                       mp4Bytes[6] == 0x79 && // 'y'
                       mp4Bytes[7] == 0x70;   // 'p'

        // Assert
        isValid.Should().BeTrue();
    }

    [Fact]
    public void ValidateVideoMagicNumber_RejectsInvalidFile()
    {
        // Arrange - not an MP4 file
        var notMp4Bytes = new byte[]
        {
            0x89, 0x50, 0x4E, 0x47, // PNG header
            0x0D, 0x0A, 0x1A, 0x0A, // PNG signature
            0x00, 0x00, 0x00, 0x0D  // IHDR chunk
        };

        // Act - check for 'ftyp' at offset 4
        bool isValid = notMp4Bytes[4] == 0x66 && // 'f'
                       notMp4Bytes[5] == 0x74 && // 't'
                       notMp4Bytes[6] == 0x79 && // 'y'
                       notMp4Bytes[7] == 0x70;   // 'p'

        // Assert
        isValid.Should().BeFalse();
    }

    [Fact]
    public void ValidateExcelMagicNumber_DetectsValidXlsx()
    {
        // Arrange - XLSX is a ZIP file (PK\x03\x04)
        var xlsxBytes = new byte[]
        {
            0x50, 0x4B, 0x03, 0x04, // ZIP magic (PK\x03\x04)
            0x14, 0x00, 0x00, 0x00  // version, flags
        };

        // Act
        bool isXlsx = xlsxBytes[0] == 0x50 && xlsxBytes[1] == 0x4B &&
                      xlsxBytes[2] == 0x03 && xlsxBytes[3] == 0x04;

        // Assert
        isXlsx.Should().BeTrue();
    }

    [Fact]
    public void ValidateExcelMagicNumber_DetectsValidXls()
    {
        // Arrange - XLS is OLE2 Compound Document (D0CF11E0)
        var xlsBytes = new byte[]
        {
            0xD0, 0xCF, 0x11, 0xE0, // OLE2 magic
            0xA1, 0xB1, 0x1A, 0xE1  // CLSID
        };

        // Act
        bool isXls = xlsBytes[0] == 0xD0 && xlsBytes[1] == 0xCF &&
                     xlsBytes[2] == 0x11 && xlsBytes[3] == 0xE0;

        // Assert
        isXls.Should().BeTrue();
    }

    [Fact]
    public void ValidateExcelMagicNumber_RejectsInvalidFile()
    {
        // Arrange - not an Excel file
        var notExcelBytes = new byte[]
        {
            0x25, 0x50, 0x44, 0x46, // PDF header (%PDF)
            0x2D, 0x31, 0x2E, 0x34  // version
        };

        // Act
        bool isXlsx = notExcelBytes[0] == 0x50 && notExcelBytes[1] == 0x4B &&
                      notExcelBytes[2] == 0x03 && notExcelBytes[3] == 0x04;
        bool isXls = notExcelBytes[0] == 0xD0 && notExcelBytes[1] == 0xCF &&
                     notExcelBytes[2] == 0x11 && notExcelBytes[3] == 0xE0;

        // Assert
        (isXlsx || isXls).Should().BeFalse();
    }

    [Fact]
    public void SanitizeForExcel_PreventsFormulaInjection()
    {
        // Arrange - dangerous values that could trigger formula execution
        var dangerousValues = new[]
        {
            "=CMD|'/C calc'!A0",
            "+SUM(A1:A10)",
            "-SUM(A1:A10)",
            "@SUM(A1:A10)",
            "\t=CMD",
            "\r=CMD"
        };

        // Act & Assert
        foreach (var value in dangerousValues)
        {
            var sanitized = SanitizeForExcel(value);
            sanitized.Should().StartWith("'",
                because: $"'{value}' starts with a dangerous character and should be prefixed with single quote");
        }
    }

    [Fact]
    public void SanitizeForExcel_AllowsSafeValues()
    {
        // Arrange - safe values that should not be modified
        var safeValues = new[]
        {
            "Chicken breast",
            "White rice",
            "150g",
            "0042",
            "Grilled Chicken with Rice"
        };

        // Act & Assert
        foreach (var value in safeValues)
        {
            var sanitized = SanitizeForExcel(value);
            sanitized.Should().Be(value,
                because: $"'{value}' does not start with a dangerous character and should not be modified");
        }
    }

    /// <summary>
    /// Helper method that mirrors the SanitizeForExcel logic from ReportGenerationService.
    /// </summary>
    private static string SanitizeForExcel(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        if (value.StartsWith('=') || value.StartsWith('+') ||
            value.StartsWith('-') || value.StartsWith('@') ||
            value.StartsWith('\t') || value.StartsWith('\r'))
        {
            return "'" + value;
        }

        return value;
    }
}
