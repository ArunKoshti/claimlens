using ClaimLens.Ingestion.Functions;

using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = FunctionsApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddSingleton<PdfTextExtractor>();
builder.Services.AddSingleton<ReportChunker>();
builder.Build().Run();