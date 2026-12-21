using Microsoft.Extensions.AI;

namespace ClaimLens.Assistant.Api.Endpoints;

public static class ChatEndpoints
{
    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/chat", async (ChatRequest request, IChatClient chatClient, CancellationToken ct) =>
        {
            // 1. Empty or whitespace message → Results.BadRequest(...)
            if (request == null || string.IsNullOrWhiteSpace(request.Message))
                Results.BadRequest();

            var response = await chatClient.GetResponseAsync(request.Message, cancellationToken: ct);
            Results.Ok(new ChatReply(response.Text));
        });

        return app;
    }
}

public record ChatRequest(string Message);
public record ChatReply(string Reply);