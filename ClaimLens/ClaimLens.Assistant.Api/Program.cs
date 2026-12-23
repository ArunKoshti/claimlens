
using ClaimLens.Assistant.Api.Agents;
using ClaimLens.Assistant.Api.Clients;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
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

        builder.Services.AddSingleton<AIAgent>(sp =>
                new ChatClientAgent(sp.GetRequiredService<IChatClient>(),
                instructions: ClaimsAgentInstructions.Text,
                name: "ClaimsAssistant"));

        builder.Services.AddControllers();
        // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
        builder.Services.AddOpenApi();

        builder.Services.AddHttpClient<ClaimsApiClient>(c => c.BaseAddress = new Uri("https+http://claims-api"));

        builder.Services.AddScoped<ClaimsTools>();

        builder.Services.AddScoped<AIAgent>(sp =>
        {
            var tools = sp.GetRequiredService<ClaimsTools>();

            return new ChatClientAgent(
                sp.GetRequiredService<IChatClient>(),
                instructions: ClaimsAgentInstructions.Text,
                name: "ClaimsAssistant",
                tools: [AIFunctionFactory.Create(tools.GetReportAsync, name: "get_report")]);
        });

        var app = builder.Build();

        app.MapDefaultEndpoints();

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference();
        }

        app.UseHttpsRedirection();

        app.UseAuthorization();

        app.MapControllers();

        app.Run();
    }
}
