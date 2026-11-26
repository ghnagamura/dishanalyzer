using DishAnalyzer.Services;

// FORCE Development environment to enable User Secrets
Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");

var builder = WebApplication.CreateBuilder(args);

// Add Razor Pages
builder.Services.AddRazorPages();

// Add Memory Cache (for server-side session storage instead of TempData cookies)
builder.Services.AddMemoryCache();

// Register services
builder.Services.AddSingleton<IExcelParsingService, ExcelParsingService>();
builder.Services.AddSingleton<IVideoProcessingService, VideoProcessingService>();
builder.Services.AddSingleton<IReportGenerationService, ReportGenerationService>();

// Configure HttpClient with timeout and resilience
builder.Services.AddHttpClient<IEdamamVisionService, EdamamVisionService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(60);
    // Add a user-agent header for proper API identification
    client.DefaultRequestHeaders.UserAgent.ParseAdd("DishAnalyzer/1.0");
});

// Configure file upload limits
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 524_288_000; // 500MB
});

var app = builder.Build();

// DIAGNOSTIC: Log environment and configuration info
var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("========================================");
logger.LogInformation("Environment: {Environment}", app.Environment.EnvironmentName);
logger.LogInformation("User Secrets enabled: {Enabled}", app.Environment.IsDevelopment());
logger.LogInformation("Configuration sources: {Count}", app.Configuration.Providers.Count());

// Check if Edamam config exists
var edamamAppId = app.Configuration["Edamam:AppId"];
var edamamAppKey = app.Configuration["Edamam:AppKey"];
logger.LogInformation("Edamam:AppId configured: {Configured}", !string.IsNullOrEmpty(edamamAppId) && edamamAppId != "YOUR_APP_ID");
logger.LogInformation("Edamam:AppKey configured: {Configured}", !string.IsNullOrEmpty(edamamAppKey) && edamamAppKey != "YOUR_APP_KEY");
logger.LogInformation("========================================");

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();
app.MapRazorPages();

// Ensure temp directory exists
var tempDir = Path.Combine(app.Environment.ContentRootPath,
    app.Configuration["Storage:TempDirectory"] ?? "temp");
Directory.CreateDirectory(tempDir);

// SECURITY: Clean up old temporary files on startup (older than 1 hour)
CleanOldTempFiles(tempDir, TimeSpan.FromHours(1));

// SECURITY: Schedule periodic cleanup of old temp files (every 30 minutes)
_ = Task.Run(async () =>
{
    while (true)
    {
        await Task.Delay(TimeSpan.FromMinutes(30));
        try
        {
            CleanOldTempFiles(tempDir, TimeSpan.FromHours(1));
        }
        catch (Exception ex)
        {
            var logger = app.Services.GetRequiredService<ILogger<Program>>();
            logger.LogWarning(ex, "Error during temp file cleanup");
        }
    }
});

app.Run();

/// <summary>
/// Cleans up temporary files older than the specified age.
/// Prevents disk space exhaustion from accumulated session files.
/// </summary>
static void CleanOldTempFiles(string tempDirectory, TimeSpan maxAge)
{
    if (!Directory.Exists(tempDirectory))
        return;

    var cutoffTime = DateTime.UtcNow - maxAge;

    foreach (var dir in Directory.GetDirectories(tempDirectory))
    {
        try
        {
            var dirInfo = new DirectoryInfo(dir);
            if (dirInfo.CreationTimeUtc < cutoffTime)
            {
                dirInfo.Delete(recursive: true);
            }
        }
        catch
        {
            // Ignore errors during cleanup (files may be in use)
        }
    }
}
