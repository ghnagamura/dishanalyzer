using DishAnalyzer.Models;
using DishAnalyzer.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory;

namespace DishAnalyzer.Pages;

public class ReportModel : PageModel
{
    private readonly IReportGenerationService _reportService;
    private readonly ILogger<ReportModel> _logger;
    private readonly IMemoryCache _cache;

    public AnalysisSession? Session { get; set; }

    public ReportModel(
        IReportGenerationService reportService,
        ILogger<ReportModel> logger,
        IMemoryCache cache)
    {
        _reportService = reportService;
        _logger = logger;
        _cache = cache;
    }

    public IActionResult OnGet(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return RedirectToPage("Index");
        }

        // SECURITY: Retrieve session from server-side cache (not client cookies)
        if (!_cache.TryGetValue($"session_{id}", out AnalysisSession? session) || session == null)
        {
            _logger.LogWarning("Session {SessionId} not found or expired", id);
            return RedirectToPage("Index");
        }

        Session = session;
        return Page();
    }

    public IActionResult OnPostDownloadExcel(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return RedirectToPage("Index");
        }

        // SECURITY: Retrieve session from server-side cache
        if (!_cache.TryGetValue($"session_{id}", out AnalysisSession? session) || session == null)
        {
            _logger.LogWarning("Session {SessionId} not found or expired for Excel download", id);
            return RedirectToPage("Index");
        }

        Session = session;

        // Generate Excel file
        var excelFileName = $"relatorio_{Session.Id}.xlsx";
        var excelPath = Path.Combine(Session.WorkingDirectory, excelFileName);

        _reportService.GenerateExcelReport(Session, excelPath);

        var fileBytes = System.IO.File.ReadAllBytes(excelPath);
        return File(fileBytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"relatorio_pratos_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
    }
}
