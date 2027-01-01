using System.Text.Json;
using ClaimLens.Assistant.Api.Search;
using Microsoft.AspNetCore.Mvc;

namespace ClaimLens.Assistant.Api.Controllers;

public record RagSearch(string Query, string? City, DateOnly? From, DateOnly? To);
public record RagQuestion(string Id, string Question, RagSearch Search, List<string> ExpectedReportIds);

[ApiController]
[Route("debug")]
public class RagCheckController(
    ReportSearchService search, IConfiguration config, IWebHostEnvironment env) : ControllerBase
{
    [HttpGet("rag-check")]
    public async Task<IActionResult> Run(CancellationToken ct)
    {
        if (!env.IsDevelopment()) return NotFound();

        var json = await System.IO.File.ReadAllTextAsync(config["RagTestQuestionsPath"]!, ct);
        var questions = JsonSerializer.Deserialize<List<RagQuestion>>(
            json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        var results = new List<object>();
        foreach (var q in questions)
        {
            var s = q.Search;
            var hits = await search.SearchAsync(s.Query, s.City, s.From, s.To, ct);

            var found = hits.Select(h => h.ReportId).Distinct().ToList();
            var missed = q.ExpectedReportIds.Except(found).ToList();
            decimal? recall = q.ExpectedReportIds.Count == 0
                ? null
                : (decimal)(q.ExpectedReportIds.Count - missed.Count) / q.ExpectedReportIds.Count;
            
            results.Add(new { q.Id, q.Question, found, missed, recall });
        }
        return Ok(results);
    }
}