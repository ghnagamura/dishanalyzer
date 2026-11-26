using System.Net;
using ClosedXML.Excel;
using DishAnalyzer.Models;

namespace DishAnalyzer.Services;

/// <summary>
/// Service responsible for generating reports in HTML and Excel formats.
/// All user-supplied and API data is HTML-encoded to prevent XSS.
/// Excel cells are sanitized to prevent CSV/formula injection.
/// </summary>
public interface IReportGenerationService
{
    /// <summary>
    /// Generates an HTML report from the analysis session.
    /// </summary>
    string GenerateHtmlReport(AnalysisSession session);

    /// <summary>
    /// Generates an Excel report from the analysis session.
    /// </summary>
    /// <param name="session">The analysis session with all data</param>
    /// <param name="outputPath">Path to save the Excel file</param>
    void GenerateExcelReport(AnalysisSession session, string outputPath);
}

public class ReportGenerationService : IReportGenerationService
{
    /// <summary>
    /// HTML-encodes a string to prevent XSS attacks.
    /// </summary>
    private static string Encode(string? value)
    {
        return WebUtility.HtmlEncode(value ?? string.Empty);
    }

    /// <summary>
    /// Sanitizes a cell value to prevent CSV/formula injection in Excel.
    /// Prefixes values starting with dangerous characters (=, +, -, @, tab, CR).
    /// </summary>
    private static string SanitizeForExcel(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        // Characters that can trigger formula execution in Excel
        if (value.StartsWith('=') || value.StartsWith('+') ||
            value.StartsWith('-') || value.StartsWith('@') ||
            value.StartsWith('\t') || value.StartsWith('\r'))
        {
            return "'" + value;
        }

        return value;
    }

    public string GenerateHtmlReport(AnalysisSession session)
    {
        // Calculate overall summary
        CalculateOverallSummary(session);

        var html = $@"<!DOCTYPE html>
<html lang=""pt-BR"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Relatório de Análise de Pratos</title>
    <style>
        * {{ margin: 0; padding: 0; box-sizing: border-box; }}
        body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background: #f5f7fa; color: #333; padding: 20px; }}
        .container {{ max-width: 1200px; margin: 0 auto; }}
        h1 {{ color: #2c3e50; margin-bottom: 10px; font-size: 1.8rem; }}
        h2 {{ color: #34495e; margin: 30px 0 15px; font-size: 1.4rem; border-bottom: 2px solid #3498db; padding-bottom: 8px; }}
        h3 {{ color: #2c3e50; margin: 20px 0 10px; font-size: 1.1rem; }}
        .session-info {{ background: white; padding: 20px; border-radius: 8px; box-shadow: 0 2px 4px rgba(0,0,0,0.1); margin-bottom: 20px; }}
        .session-info p {{ margin: 5px 0; }}
        .summary-cards {{ display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 15px; margin-bottom: 30px; }}
        .card {{ background: white; padding: 20px; border-radius: 8px; box-shadow: 0 2px 4px rgba(0,0,0,0.1); text-align: center; }}
        .card .value {{ font-size: 2rem; font-weight: bold; color: #3498db; }}
        .card .label {{ color: #7f8c8d; margin-top: 5px; }}
        table {{ width: 100%; border-collapse: collapse; background: white; border-radius: 8px; overflow: hidden; box-shadow: 0 2px 4px rgba(0,0,0,0.1); margin-bottom: 20px; }}
        th {{ background: #3498db; color: white; padding: 12px 15px; text-align: left; font-weight: 600; }}
        td {{ padding: 10px 15px; border-bottom: 1px solid #ecf0f1; }}
        tr:hover {{ background: #f8f9fa; }}
        .card-number {{ font-weight: bold; color: #2c3e50; }}
        .weight {{ text-align: right; font-family: monospace; }}
        .dish-section {{ background: white; padding: 20px; border-radius: 8px; box-shadow: 0 2px 4px rgba(0,0,0,0.1); margin-bottom: 20px; }}
        .labels {{ display: flex; flex-wrap: wrap; gap: 5px; margin-top: 5px; }}
        .label-tag {{ background: #e8f4fd; color: #2980b9; padding: 3px 8px; border-radius: 12px; font-size: 0.8rem; }}
        .problem {{ background: #fde8e8; color: #c0392b; padding: 3px 8px; border-radius: 12px; font-size: 0.8rem; }}
        .footer {{ text-align: center; color: #95a5a6; margin-top: 40px; padding: 20px; }}
        .btn {{ display: inline-block; background: #27ae60; color: white; padding: 10px 20px; border-radius: 5px; text-decoration: none; margin-top: 15px; }}
        .btn:hover {{ background: #219a52; }}
    </style>
</head>
<body>
    <div class=""container"">
        <h1>🍽️ Relatório de Análise de Pratos</h1>

        <div class=""session-info"">
            <p><strong>Vídeo:</strong> {Encode(session.VideoFileName)}</p>
            <p><strong>Arquivo Softcom:</strong> {Encode(session.ExcelFileName)}</p>
            <p><strong>Data da Análise:</strong> {Encode(session.CreatedAt.ToString("dd/MM/yyyy HH:mm"))}</p>
            <p><strong>Total de Transações:</strong> {session.Transactions.Count}</p>
        </div>";

        // Summary cards
        if (session.OverallSummary != null)
        {
            html += $@"
        <h2>📊 Resumo Geral</h2>
        <div class=""summary-cards"">
            <div class=""card"">
                <div class=""value"">{session.OverallSummary.TotalDishes}</div>
                <div class=""label"">Pratos Analisados</div>
            </div>
            <div class=""card"">
                <div class=""value"">{session.OverallSummary.GrandTotalWeight:F0}g</div>
                <div class=""label"">Peso Total</div>
            </div>
            <div class=""card"">
                <div class=""value"">{session.OverallSummary.GrandTotalCalories:F0}</div>
                <div class=""label"">Calorias Totais (kcal)</div>
            </div>
        </div>";

            // Aggregated ingredients table
            if (session.OverallSummary.AggregatedIngredients.Count > 0)
            {
                html += @"
        <h2>🥘 Ingredientes Consolidados (Todos os Pratos)</h2>
        <table>
            <thead>
                <tr>
                    <th>Ingrediente</th>
                    <th style=""text-align: right;"">Peso Total (g)</th>
                </tr>
            </thead>
            <tbody>";

                foreach (var ingredient in session.OverallSummary.AggregatedIngredients
                    .OrderByDescending(x => x.Value))
                {
                    html += $@"
                <tr>
                    <td>{Encode(ingredient.Key)}</td>
                    <td class=""weight"">{ingredient.Value:F1}</td>
                </tr>";
                }

                html += @"
            </tbody>
        </table>";
            }
        }

        // Per-dish details
        html += @"
        <h2>🍴 Detalhamento por Prato</h2>";

            foreach (var frame in session.Frames.Where(f => f.IsAnalyzed))
            {
                var result = frame.AnalysisResult!;
                html += $@"
        <div class=""dish-section"">
            <h3>Comanda #{Encode(frame.CardNumber)} — {Encode(frame.Timestamp.ToString(@"hh\:mm\:ss"))}</h3>
            <p><strong>Prato detectado:</strong> {Encode(result.DishLabel)}</p>
            <p><strong>Peso total:</strong> {result.TotalWeight:F0}g | <strong>Calorias:</strong> {result.Calories:F0} kcal</p>";

                if (result.Ingredients.Count == 0)
                {
                    html += @"
            <div style=""background-color: #fff3cd; border: 1px solid #ffc107; padding: 15px; border-radius: 5px; margin: 10px 0;"">
                <strong>⚠️ Nenhum ingrediente detectado</strong>
                <p style=""margin: 10px 0 0 0;"">A API Edamam identificou o prato mas não conseguiu detectar ingredientes individuais. Isso pode ocorrer porque:</p>
                <ul style=""margin: 10px 0 0 0;"">
                    <li>A imagem tem resolução muito baixa</li>
                    <li>O prato não foi reconhecido pelo modelo de IA</li>
                    <li>A API Vision está em modo Beta com detecção limitada</li>
                </ul>
                <p style=""margin: 10px 0 0 0;""><strong>Dica:</strong> Tente usar imagens de maior resolução (mínimo 1024x1024) com boa iluminação</p>
            </div>";
                }
            if (result.CuisineTypes.Count > 0)
            {
                html += $@"<p><strong>Tipo de cozinha:</strong> {Encode(string.Join(", ", result.CuisineTypes))}</p>";
            }

            if (result.DietLabels.Count > 0 || result.HealthLabels.Count > 0)
            {
                html += @"<div class=""labels"">";
                foreach (var label in result.DietLabels.Concat(result.HealthLabels))
                {
                    html += $@"<span class=""label-tag"">{Encode(label)}</span>";
                }
                html += @"</div>";
            }

            if (result.Problems.Count > 0)
            {
                html += @"<div class=""labels"" style=""margin-top: 8px;"">";
                foreach (var problem in result.Problems)
                {
                    html += $@"<span class=""problem"">⚠️ {Encode(problem)}</span>";
                }
                html += @"</div>";
            }

            // Ingredients table for this dish
            html += $@"
            <table style=""margin-top: 15px;"">
                <thead>
                    <tr>
                        <th>Ingrediente</th>
                        <th>Categoria</th>
                        <th style=""text-align: right;"">Peso (g)</th>
                        <th style=""text-align: right;"">Qtd</th>
                        <th>Medida</th>
                    </tr>
                </thead>
                <tbody>";

            foreach (var ing in result.Ingredients.OrderByDescending(i => i.Weight))
            {
                html += $@"
                    <tr>
                        <td>{Encode(ing.Food)}</td>
                        <td>{Encode(ing.FoodCategory)}</td>
                        <td class=""weight"">{ing.Weight:F1}</td>
                        <td class=""weight"">{ing.Quantity:F2}</td>
                        <td>{Encode(ing.Measure)}</td>
                    </tr>";
            }

            html += @"
                </tbody>
            </table>
        </div>";
        }

        html += $@"
        <div class=""footer"">
            <p>Relatório gerado por DishAnalyzer em {Encode(DateTime.Now.ToString("dd/MM/yyyy HH:mm"))}</p>
            <p>Análise nutricional fornecida por Edamam Food Database API</p>
        </div>
    </div>
</body>
</html>";

        return html;
    }

    public void GenerateExcelReport(AnalysisSession session, string outputPath)
    {
        CalculateOverallSummary(session);

        using var workbook = new XLWorkbook();

        // Sheet 1: Summary
        var summarySheet = workbook.Worksheets.Add("Resumo");
        summarySheet.Cell(1, 1).Value = "Relatório de Análise de Pratos";
        summarySheet.Cell(1, 1).Style.Font.Bold = true;
        summarySheet.Cell(1, 1).Style.Font.FontSize = 14;

        summarySheet.Cell(3, 1).Value = "Vídeo:";
        summarySheet.Cell(3, 2).Value = SanitizeForExcel(session.VideoFileName);
        summarySheet.Cell(4, 1).Value = "Arquivo Softcom:";
        summarySheet.Cell(4, 2).Value = SanitizeForExcel(session.ExcelFileName);
        summarySheet.Cell(5, 1).Value = "Data da Análise:";
        summarySheet.Cell(5, 2).Value = session.CreatedAt.ToString("dd/MM/yyyy HH:mm");

        if (session.OverallSummary != null)
        {
            summarySheet.Cell(7, 1).Value = "Resumo Geral";
            summarySheet.Cell(7, 1).Style.Font.Bold = true;
            summarySheet.Cell(7, 1).Style.Font.FontSize = 12;

            summarySheet.Cell(8, 1).Value = "Total de Pratos:";
            summarySheet.Cell(8, 2).Value = session.OverallSummary.TotalDishes;
            summarySheet.Cell(9, 1).Value = "Peso Total (g):";
            summarySheet.Cell(9, 2).Value = session.OverallSummary.GrandTotalWeight;
            summarySheet.Cell(10, 1).Value = "Calorias Totais (kcal):";
            summarySheet.Cell(10, 2).Value = session.OverallSummary.GrandTotalCalories;

            // Aggregated ingredients
            summarySheet.Cell(12, 1).Value = "Ingredientes Consolidados";
            summarySheet.Cell(12, 1).Style.Font.Bold = true;
            summarySheet.Cell(12, 1).Style.Font.FontSize = 12;

            summarySheet.Cell(13, 1).Value = "Ingrediente";
            summarySheet.Cell(13, 2).Value = "Peso Total (g)";
            summarySheet.Cell(13, 1).Style.Font.Bold = true;
            summarySheet.Cell(13, 2).Style.Font.Bold = true;

            int row = 14;
            foreach (var ingredient in session.OverallSummary.AggregatedIngredients
                .OrderByDescending(x => x.Value))
            {
                summarySheet.Cell(row, 1).Value = SanitizeForExcel(ingredient.Key);
                summarySheet.Cell(row, 2).Value = Math.Round(ingredient.Value, 1);
                row++;
            }

            summarySheet.Columns().AdjustToContents();
        }

        // Sheet 2: Detail per dish
        var detailSheet = workbook.Worksheets.Add("Detalhamento por Prato");
        detailSheet.Cell(1, 1).Value = "Comanda";
        detailSheet.Cell(1, 2).Value = "Horário";
        detailSheet.Cell(1, 3).Value = "Prato Detectado";
        detailSheet.Cell(1, 4).Value = "Ingrediente";
        detailSheet.Cell(1, 5).Value = "Categoria";
        detailSheet.Cell(1, 6).Value = "Peso (g)";
        detailSheet.Cell(1, 7).Value = "Quantidade";
        detailSheet.Cell(1, 8).Value = "Medida";
        detailSheet.Cell(1, 9).Value = "Calorias (kcal)";

        // Style header
        for (int col = 1; col <= 9; col++)
        {
            detailSheet.Cell(1, col).Style.Font.Bold = true;
            detailSheet.Cell(1, col).Style.Fill.BackgroundColor = XLColor.RoyalBlue;
            detailSheet.Cell(1, col).Style.Font.FontColor = XLColor.White;
        }

        int detailRow = 2;
        foreach (var frame in session.Frames.Where(f => f.IsAnalyzed))
        {
            var result = frame.AnalysisResult!;

            foreach (var ing in result.Ingredients.OrderByDescending(i => i.Weight))
            {
                detailSheet.Cell(detailRow, 1).Value = SanitizeForExcel(frame.CardNumber);
                detailSheet.Cell(detailRow, 2).Value = frame.Timestamp.ToString(@"hh\:mm\:ss");
                detailSheet.Cell(detailRow, 3).Value = SanitizeForExcel(result.DishLabel);
                detailSheet.Cell(detailRow, 4).Value = SanitizeForExcel(ing.Food);
                detailSheet.Cell(detailRow, 5).Value = SanitizeForExcel(ing.FoodCategory);
                detailSheet.Cell(detailRow, 6).Value = Math.Round(ing.Weight, 1);
                detailSheet.Cell(detailRow, 7).Value = Math.Round(ing.Quantity, 2);
                detailSheet.Cell(detailRow, 8).Value = SanitizeForExcel(ing.Measure);

                // Get calories for this ingredient if available
                if (ing.Nutrients.TryGetValue("ENERC_KCAL", out var kcal))
                {
                    detailSheet.Cell(detailRow, 9).Value = Math.Round(kcal.Quantity, 1);
                }

                detailRow++;
            }
        }

        detailSheet.Columns().AdjustToContents();

        // Sheet 3: Transactions (raw data from Softcom)
        var transSheet = workbook.Worksheets.Add("Transações Softcom");
        transSheet.Cell(1, 1).Value = "Cartão Comanda";
        transSheet.Cell(1, 2).Value = "Horário";
        transSheet.Cell(1, 3).Value = "Status";

        for (int col = 1; col <= 3; col++)
        {
            transSheet.Cell(1, col).Style.Font.Bold = true;
            transSheet.Cell(1, col).Style.Fill.BackgroundColor = XLColor.RoyalBlue;
            transSheet.Cell(1, col).Style.Font.FontColor = XLColor.White;
        }

        int transRow = 2;
        foreach (var frame in session.Frames)
        {
            transSheet.Cell(transRow, 1).Value = SanitizeForExcel(frame.CardNumber);
            transSheet.Cell(transRow, 2).Value = frame.Timestamp.ToString(@"hh\:mm\:ss");
            transSheet.Cell(transRow, 3).Value = frame.IsAnalyzed ? "Analisado" :
                (frame.ErrorMessage != null ? $"Erro: {frame.ErrorMessage}" : "Pendente");
            transRow++;
        }

        transSheet.Columns().AdjustToContents();

        // Save workbook
        workbook.SaveAs(outputPath);
    }

    private void CalculateOverallSummary(AnalysisSession session)
    {
        var summary = new OverallSummary();
        var analyzedFrames = session.Frames.Where(f => f.IsAnalyzed).ToList();

        summary.TotalDishes = analyzedFrames.Count;

        foreach (var frame in analyzedFrames)
        {
            var result = frame.AnalysisResult!;
            summary.GrandTotalWeight += result.TotalWeight;
            summary.GrandTotalCalories += result.Calories;

            // Aggregate ingredients
            foreach (var ing in result.Ingredients)
            {
                if (!summary.AggregatedIngredients.ContainsKey(ing.Food))
                    summary.AggregatedIngredients[ing.Food] = 0;
                summary.AggregatedIngredients[ing.Food] += ing.Weight;

                // Aggregate nutrients
                foreach (var nutrient in ing.Nutrients)
                {
                    if (!summary.AggregatedNutrients.ContainsKey(nutrient.Key))
                    {
                        summary.AggregatedNutrients[nutrient.Key] = new NutrientValue
                        {
                            Label = nutrient.Value.Label,
                            Unit = nutrient.Value.Unit
                        };
                    }
                    summary.AggregatedNutrients[nutrient.Key].Quantity += nutrient.Value.Quantity;
                }
            }
        }

        session.OverallSummary = summary;
    }
}
