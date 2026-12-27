using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimLens.PdfGenerator;
using ClaimLens.SeedData;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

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

// Aspire sets this. Without it, the tool only writes the PDFs to disk.
var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__blobs");
if (connectionString is null)
{
    Console.WriteLine("No blob connection, so nothing was uploaded. Start it from the Aspire dashboard.");
    return 0;
}

var container = new BlobServiceClient(connectionString).GetBlobContainerClient("reports");
await container.CreateIfNotExistsAsync();

foreach (var file in files)
{
    var name = $"{Path.GetFileNameWithoutExtension(file)}.pdf";
    await container.GetBlobClient(name).UploadAsync(
        Path.Combine(outputDir, name),
        new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = "application/pdf" } });
}

var count = 0;
await foreach (var blob in container.GetBlobsAsync())
    count++;

Console.WriteLine($"Uploaded {files.Length}. The container now holds {count} blob(s).");
return 0;

static string FindRepoRoot()
{
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        if (File.Exists(Path.Combine(dir.FullName, "global.json")))
            return dir.FullName;
    throw new InvalidOperationException("Repo root (the folder with global.json) not found");
}
