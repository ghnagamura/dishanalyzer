using DishAnalyzer.Services;

var builder = WebApplication.CreateBuilder(args);

// Add Razor Pages
builder.Services.AddRazorPages();

// Register services
builder.Services.AddSingleton<IExcelParsingService, ExcelParsingService>();
builder.Services.AddSingleton<IVideoProcessingService, VideoProcessingService>();
builder.Services.AddSingleton<IReportGenerationService, ReportGenerationService>();
builder.Services.AddHttpClient<IEdamamVisionService, EdamamVisionService>();

// Configure file upload limits
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 524_288_000; // 500MB
});

var app = builder.Build();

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

app.Run();
