using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimLens.DataGenerator;
using ClaimLens.SeedData;

// Synthetic data only: every person, phone, plate, licence and policy below is generated.
// Deterministic: same code + same lists => byte-identical files. Never use DateTime.Now here.

const int ReportCount = 200;
const int FilingWindowDays = 30;   // keep in sync with ClaimFilingWindowDays in Claims.Api
var referenceNow = new DateTimeOffset(2026, 12, 15, 18, 0, 0, ReportGenerator.Ist);

var outputDir = args.Length > 0 ? Path.GetFullPath(args[0]) : Path.Combine(FindRepoRoot(), "data", "reports");

var generator = new ReportGenerator(referenceNow, FilingWindowDays);
var reports = new List<SeedReport>(ReportCount);
for (var i = 1; i <= ReportCount; i++)
    reports.Add(generator.Generate(i));

reports = Numbering.Assign(reports);

Directory.CreateDirectory(outputDir);
foreach (var stale in Directory.GetFiles(outputDir, "AR-*.json"))
    File.Delete(stale);

var json = new JsonSerializerOptions
{
    WriteIndented = true,
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    // Without this, Devanagari is written as \u0920 escapes. Safe here: these files are never embedded in HTML.
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    Converters = { new JsonStringEnumConverter() },
};

foreach (var report in reports)
    File.WriteAllText(Path.Combine(outputDir, $"{report.AccidentNumber}.json"), JsonSerializer.Serialize(report, json));

PrintSummary(reports, outputDir);

static string FindRepoRoot()
{
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        if (File.Exists(Path.Combine(dir.FullName, "global.json")))
            return dir.FullName;
    return Directory.GetCurrentDirectory();
}

static void PrintSummary(List<SeedReport> reports, string outputDir)
{
    var claims = reports.SelectMany(r => r.Claims).ToList();
    Console.WriteLine($"Wrote {reports.Count} reports to {outputDir}");
    Console.WriteLine($"Accidents without a claim: {reports.Count(r => r.Claims.Count == 0)}   Claims: {claims.Count}   Re-filed: {claims.Count(c => c.PreviousClaimNumber is not null)}");
    Console.WriteLine("Claim status: " + string.Join(", ",
        claims.GroupBy(c => c.StatusChanges[^1].To).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}")));
    Console.WriteLine("Scenario:     " + string.Join(", ",
        reports.GroupBy(r => r.Scenario).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}")));
    Console.WriteLine("City:         " + string.Join(", ",
        reports.GroupBy(r => r.City).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}")));
    var statements = reports.SelectMany(r => r.Involvements).Select(i => i.Statement).OfType<string>().ToList();
    var hindi = statements.Count(s => s.Any(ch => ch is >= '\u0900' and <= '\u097F'));
    Console.WriteLine($"Statements:   {statements.Count} ({hindi} in Devanagari)");
}

/// <summary>
/// Real numbers are assigned after all reports exist: AR by ReportedAt (IST date), CL by FiledAt (IST date),
/// as in docs/domain.md. NNN restarts every day.
/// </summary>
internal static class Numbering
{
    public static List<SeedReport> Assign(List<SeedReport> reports)
    {
        var accidentNumbers = Number("AR", reports.Select(r => (r.AccidentNumber, r.ReportedAt)));
        var claimNumbers = Number("CL", reports.SelectMany(r => r.Claims).Select(c => (c.ClaimNumber, c.FiledAt)));

        return reports
            .Select(r => r with
            {
                AccidentNumber = accidentNumbers[r.AccidentNumber],
                Claims = r.Claims.Select(c => c with
                {
                    ClaimNumber = claimNumbers[c.ClaimNumber],
                    PreviousClaimNumber = c.PreviousClaimNumber is null ? null : claimNumbers[c.PreviousClaimNumber],
                }).ToList(),
            })
            .OrderBy(r => r.AccidentNumber, StringComparer.Ordinal)
            .ToList();
    }

    private static Dictionary<string, string> Number(string prefix, IEnumerable<(string TempKey, DateTimeOffset At)> items)
    {
        var perDay = new Dictionary<DateOnly, int>();
        var result = new Dictionary<string, string>();
        foreach (var (tempKey, at) in items.OrderBy(x => x.At).ThenBy(x => x.TempKey, StringComparer.Ordinal))
        {
            var day = DateOnly.FromDateTime(at.ToOffset(ReportGenerator.Ist).DateTime);
            perDay[day] = perDay.GetValueOrDefault(day) + 1;
            result[tempKey] = $"{prefix}-{day:yyMMdd}-{perDay[day]:D3}";
        }
        return result;
    }
}
