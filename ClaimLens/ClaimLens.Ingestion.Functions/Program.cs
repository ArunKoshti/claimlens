using Azure;
using Azure.AI.OpenAI;
using Azure.Search.Documents.Indexes;
using ClaimLens.Ingestion.Functions;
using ClaimLens.Search;
using CommunityToolkit.VectorData.AzureAISearch;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.VectorData;
using System.ClientModel;
using System.ClientModel.Primitives;

var builder = FunctionsApplication.CreateBuilder(args);
builder.AddServiceDefaults();

IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator =
    new AzureOpenAIClient(
            new Uri(builder.Configuration["AzureOpenAI:Endpoint"]
                ?? throw new InvalidOperationException("AzureOpenAI:Endpoint is missing")),
            new ApiKeyCredential(builder.Configuration["AzureOpenAI:Key"]
                ?? throw new InvalidOperationException("AzureOpenAI:Key is missing")),
            new AzureOpenAIClientOptions { RetryPolicy = new ClientRetryPolicy(maxRetries: 8) })
        .GetEmbeddingClient(builder.Configuration["AzureOpenAI:EmbeddingDeployment"]
            ?? throw new InvalidOperationException("AzureOpenAI:EmbeddingDeployment is missing"))
        .AsIEmbeddingGenerator();

builder.Services.AddEmbeddingGenerator(embeddingGenerator)
    .UseLogging()
    .UseOpenTelemetry(sourceName: "ClaimLens.Assistant");

var endpoint = Environment.GetEnvironmentVariable("AzureSearch__Endpoint")
    ?? throw new InvalidOperationException("AzureSearch__Endpoint is missing. Start this from the Aspire dashboard.");
var key = Environment.GetEnvironmentVariable("AzureSearch__Key")
    ?? throw new InvalidOperationException("AzureSearch__Key is missing. Start this from the Aspire dashboard.");
var store = new AzureAISearchVectorStore(new SearchIndexClient(new Uri(endpoint), new AzureKeyCredential(key)));

builder.Services.AddSingleton<PdfTextExtractor>();
builder.Services.AddSingleton<ReportChunker>();
builder.Services.AddSingleton<VectorStoreCollection<string, ReportChunk>>(
    _ => store.GetCollection<string, ReportChunk>("report-chunks"));
builder.Build().Run();