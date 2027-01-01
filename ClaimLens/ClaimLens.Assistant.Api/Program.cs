
using Azure;
using Azure.AI.OpenAI;
using Azure.Search.Documents.Indexes;
using ClaimLens.Assistant.Api.Agents;
using ClaimLens.Assistant.Api.Clients;
using ClaimLens.Assistant.Api.Conversations;
using ClaimLens.Assistant.Api.Search;
using ClaimLens.Search;
using CommunityToolkit.VectorData.AzureAISearch;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;
using OllamaSharp;
using OpenAI;
using Scalar.AspNetCore;
using System.ClientModel;

namespace ClaimLens.Assistant.Api;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.AddServiceDefaults();

        IChatClient innerClient = builder.Configuration["ChatProvider"] switch
        {
            "AzureOpenAI" => new AzureOpenAIClient(
                    new Uri(builder.Configuration["AzureOpenAI:Endpoint"]
                        ?? throw new InvalidOperationException("azure-openai-endpoint is missing")),
                    new ApiKeyCredential(builder.Configuration["AzureOpenAI:Key"]
                        ?? throw new InvalidOperationException("azure-openai-key is missing")))
                .GetChatClient(builder.Configuration["AzureOpenAI:Deployment"]
                    ?? throw new InvalidOperationException("AzureOpenAI:Deployment is missing"))
                .AsIChatClient(),

            "Ollama" => new OllamaApiClient(
                new Uri(builder.Configuration["Ollama:Endpoint"]!),
                builder.Configuration["Ollama:Model"]!),

            "GitHubModels" => new OpenAIClient(
                    new ApiKeyCredential(builder.Configuration["GitHubModels:Token"]
                        ?? throw new InvalidOperationException("GitHubModels:Token is missing")),
                    new OpenAIClientOptions { Endpoint = new Uri(builder.Configuration["GitHubModels:Endpoint"]!) })
                .GetChatClient(builder.Configuration["GitHubModels:Model"]!)
                .AsIChatClient(),

            var other => throw new InvalidOperationException($"Unknown ChatProvider '{other}'")
        };

        // Add services to the container.
        builder.Services.AddChatClient(innerClient)
            .UseLogging()
            .UseOpenTelemetry(sourceName: "ClaimLens.Assistant", configure: o => o.EnableSensitiveData = true);

        builder.Services.AddEmbeddingGenerator(new AzureOpenAIClient(
                    new Uri(builder.Configuration["AzureOpenAI:Endpoint"]
                        ?? throw new InvalidOperationException("AzureOpenAI:Endpoint is missing")),
                    new ApiKeyCredential(builder.Configuration["AzureOpenAI:Key"]
                        ?? throw new InvalidOperationException("AzureOpenAI:Key is missing")))
                .GetEmbeddingClient(builder.Configuration["AzureOpenAI:EmbeddingDeployment"]
                    ?? throw new InvalidOperationException("AzureOpenAI:EmbeddingDeployment is missing"))
                .AsIEmbeddingGenerator())
            .UseLogging()
            .UseOpenTelemetry(sourceName: "ClaimLens.Assistant");

        var searchEndpoint = builder.Configuration["AzureSearch:Endpoint"]
            ?? throw new InvalidOperationException("AzureSearch:Endpoint is missing");
        var searchKey = builder.Configuration["AzureSearch:Key"]
            ?? throw new InvalidOperationException("AzureSearch:Key is missing");
        var vectorStore = new AzureAISearchVectorStore(
            new SearchIndexClient(new Uri(searchEndpoint), new AzureKeyCredential(searchKey)));
        builder.Services.AddSingleton<VectorStoreCollection<string, ReportChunk>>(
            _ => vectorStore.GetCollection<string, ReportChunk>("report-chunks"));

        builder.Services.AddControllers();
        // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
        builder.Services.AddOpenApi();

        builder.Services.AddHttpClient<ClaimsApiClient>(c => c.BaseAddress = new Uri("https+http://claims-api"));

        builder.Services.AddMemoryCache();
        builder.Services.AddSingleton<IConversationStore, InMemoryConversationStore>();
        builder.Services.AddScoped<ClaimsTools>();
        builder.Services.AddScoped<ReportSearchService>();

        builder.Services.AddScoped<AIAgent>(sp =>
        {
            var tools = sp.GetRequiredService<ClaimsTools>();
            var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromMinutes(330)).DateTime);

            return new ChatClientAgent(
                sp.GetRequiredService<IChatClient>(),
                instructions: ClaimsAgentInstructions.Build(today),
                name: "ClaimsAssistant",
                tools:
                [
                    AIFunctionFactory.Create(tools.GetReportAsync, name: "get_report"),
                    AIFunctionFactory.Create(tools.GetClaimStatusAsync, name: "get_claim_status"),
                    AIFunctionFactory.Create(tools.SearchReportsAsync, name: "search_reports")
                ]);
        });

        var app = builder.Build();

        app.MapDefaultEndpoints();

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            // Temporary: remove once search_reports works
            app.MapGet("/debug/search", async (
                string query, string? city, DateOnly? from, DateOnly? to,
                ReportSearchService search, CancellationToken ct) =>
                    Results.Ok(await search.SearchAsync(query, city, from, to, ct)));
            app.MapOpenApi();
            app.MapScalarApiReference();
        }

        app.UseHttpsRedirection();

        app.UseAuthorization();

        app.MapControllers();

        app.Run();
    }
}
