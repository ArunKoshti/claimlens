using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimLens.PdfGenerator;
using ClaimLens.SeedData;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

// Turns data/reports/AR-*.json into data/pdfs/AR-*.pdf. The JSON stays the source of truth.
// One argument (e.g. AR-260601-001) creates only that report; no argument creates all of them.

QuestPDF.Settings.License = LicenseType.Community;
QuestPDF.Settings.UseSystemFonts = true;

var repoRoot = FindRepoRoot();
var reportsDir = Path.Combine(repoRoot, "data", "reports");
var outputDir = Path.Combine(repoRoot, "data", "pdfs");
Directory.CreateDirectory(outputDir);

// Must match the options ClaimLens.DataGenerator writes with.
var json = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    Converters = { new JsonStringEnumConverter() },
};

var pattern = args.Length > 0 ? $"{args[0]}.json" : "AR-*.json";
var files = Directory.GetFiles(reportsDir, pattern);
if (files.Length == 0)
{
    Console.Error.WriteLine($"No report matches {pattern} in {reportsDir}");
    return 1;
}

foreach (var file in files)
{
    var report = JsonSerializer.Deserialize<SeedReport>(File.ReadAllText(file), json)
        ?? throw new InvalidOperationException($"{file} is empty");

    new ReportDocument(report).GeneratePdf(Path.Combine(outputDir, $"{report.AccidentNumber}.pdf"));
}

Console.WriteLine($"Wrote {files.Length} PDF(s) to {outputDir}");
return 0;

static string FindRepoRoot()
{
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        if (File.Exists(Path.Combine(dir.FullName, "global.json")))
            return dir.FullName;
    throw new InvalidOperationException("Repo root (the folder with global.json) not found");
}
