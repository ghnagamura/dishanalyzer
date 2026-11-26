using DishAnalyzer.Models;
using Xabe.FFmpeg;
using Xabe.FFmpeg.Downloader;

namespace DishAnalyzer.Services;

/// <summary>
/// Service responsible for extracting frames from video files at specific timestamps.
/// Uses Xabe.FFmpeg which auto-downloads FFmpeg binaries on first use.
/// </summary>
public interface IVideoProcessingService
{
    /// <summary>
    /// Initializes FFmpeg (downloads binaries if needed).
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    /// Extracts a single frame from a video at the specified timestamp.
    /// </summary>
    /// <param name="videoPath">Path to the video file</param>
    /// <param name="timestamp">Timestamp to extract the frame from</param>
    /// <param name="outputPath">Path to save the extracted frame</param>
    /// <returns>True if extraction was successful</returns>
    Task<bool> ExtractFrameAsync(string videoPath, TimeSpan timestamp, string outputPath);

    /// <summary>
    /// Extracts multiple frames from a video at the specified timestamps.
    /// </summary>
    /// <param name="videoPath">Path to the video file</param>
    /// <param name="transactions">List of transactions with timestamps</param>
    /// <param name="outputDirectory">Directory to save extracted frames</param>
    /// <returns>List of frame analyses with paths</returns>
    Task<List<FrameAnalysis>> ExtractFramesAsync(string videoPath, List<TransactionRecord> transactions, string outputDirectory);
}

public class VideoProcessingService : IVideoProcessingService
{
    private bool _initialized = false;

    public async Task InitializeAsync()
    {
        if (_initialized) return;

        // Set the directory where FFmpeg binaries will be stored
        var ffmpegDir = Path.Combine(Path.GetTempPath(), "DishAnalyzer", "ffmpeg");
        Directory.CreateDirectory(ffmpegDir);
        FFmpeg.SetExecutablesPath(ffmpegDir);

        // Download FFmpeg binaries using Xabe.FFmpeg.Downloader
        try
        {
            await FFmpegDownloader.GetLatestVersion(FFmpegVersion.Official, ffmpegDir);
        }
        catch
        {
            // Ignore errors during initial download attempt.
            // The actual extraction will fail with a clear error if FFmpeg is not available.
        }

        _initialized = true;
    }

    public async Task<bool> ExtractFrameAsync(string videoPath, TimeSpan timestamp, string outputPath)
    {
        await EnsureInitialized();

        try
        {
            // Use FFmpeg.Conversions.FromSnippet.Snapshot to extract a single frame
            // Signature: Snapshot(string inputPath, string outputPath, TimeSpan timestamp)
            IConversion conversion = await FFmpeg.Conversions.FromSnippet.Snapshot(videoPath, outputPath, timestamp);
            await conversion.Start();

            return File.Exists(outputPath);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to extract frame at {timestamp}: {ex.Message}", ex);
        }
    }

    public async Task<List<FrameAnalysis>> ExtractFramesAsync(
        string videoPath,
        List<TransactionRecord> transactions,
        string outputDirectory)
    {
        await EnsureInitialized();

        Directory.CreateDirectory(outputDirectory);

        var frames = new List<FrameAnalysis>();

        for (int i = 0; i < transactions.Count; i++)
        {
            var transaction = transactions[i];
            var frameFileName = $"frame_{i + 1:D3}_{transaction.CardNumber}.jpg";
            var framePath = Path.Combine(outputDirectory, frameFileName);

            var frameAnalysis = new FrameAnalysis
            {
                CardNumber = transaction.CardNumber,
                Timestamp = transaction.Timestamp,
                FramePath = framePath
            };

            try
            {
                var success = await ExtractFrameAsync(videoPath, transaction.Timestamp, framePath);
                if (!success)
                {
                    frameAnalysis.ErrorMessage = "Frame extraction returned no output file.";
                }
            }
            catch (Exception ex)
            {
                frameAnalysis.ErrorMessage = ex.Message;
            }

            frames.Add(frameAnalysis);
        }

        return frames;
    }

    private async Task EnsureInitialized()
    {
        if (!_initialized)
        {
            await InitializeAsync();
        }
    }
}
