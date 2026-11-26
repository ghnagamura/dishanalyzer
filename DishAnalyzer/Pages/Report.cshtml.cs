using DishAnalyzer.Models;
using DishAnalyzer.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DishAnalyzer.Pages;

public class ReportModel : PageModel
{
    private readonly IReportGenerationService _reportService;
    private readonly ILogger<ReportModel> _logger;

    public AnalysisSession? Session { get; set; }

    public ReportModel(
        IReportGenerationService reportService,
        ILogger<ReportModel> logger)
    {
        _reportService = reportService;
        _logger = logger;
    }

    public IActionResult OnGet()
    {
        var sessionJson = TempData["SessionData"]?.ToString();
        if (string.IsNullOrEmpty(sessionJson))
        {
            return Page();
        }

        Session = System.Text.Json.JsonSerializer.Deserialize<AnalysisSession>(sessionJson);
        return Page();
    }

    public IActionResult OnPostDownloadExcel()
    {
        var sessionJson = TempData["SessionData"]?.ToString();
        if (string.IsNullOrEmpty(sessionJson))
        {
            return RedirectToPage("Index");
        }

        Session = System.Text.Json.JsonSerializer.Deserialize<AnalysisSession>(sessionJson);
        if (Session == null)
        {
            return RedirectToPage("Index");
        }

        // Generate Excel file
        var excelFileName = $"relatorio_{Session.Id}.xlsx";
        var excelPath = Path.Combine(Session.WorkingDirectory, excelFileName);

        _reportService.GenerateExcelReport(Session, excelPath);

        // Re-store session data so it's available after post
        TempData["SessionData"] = System.Text.Json.JsonSerializer.Serialize(Session);

        var fileBytes = System.IO.File.ReadAllBytes(excelPath);
        return File(fileBytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"relatorio_pratos_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
    }
}
