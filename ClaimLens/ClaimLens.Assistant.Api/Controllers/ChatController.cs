using ClaimLens.Assistant.Api.Agents;
using ClaimLens.Assistant.Api.Conversations;
using Microsoft.Agents.AI;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace ClaimLens.Assistant.Api.Controllers;

[ApiController]
[Route("chat")]
public class ChatController(AIAgent agent, IConversationStore conversation, ILogger<ChatController> logger) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<ChatReply>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ChatReply>> Post(ChatRequest request, CancellationToken ct)
    {
        AgentSession? agentSession;
        Guid conversationId;

        if (request.ConversationId is null)
        {
            conversationId = Guid.NewGuid();
            agentSession = await agent.CreateSessionAsync(ct);
        }
        else
        {
            conversationId = request.ConversationId.Value;
            agentSession = await conversation.GetAsync(request.ConversationId.Value, ct);

            if (agentSession == null)
                return Problem(detail: "Conversation not found or expired. Start a new one.",
                    statusCode: StatusCodes.Status404NotFound);
        }

        var response = await agent.RunAsync(request.Message, agentSession, cancellationToken: ct);

        WarnOnUnsourcedAccidentNumbers(response, request.Message, conversationId);

        await conversation.SaveAsync(conversationId, agentSession, ct);

        return Ok(new ChatReply(response.Text, conversationId));
    }

    // Warn only: a follow-up may correctly cite a report from an earlier turn.
    private void WarnOnUnsourcedAccidentNumbers(AgentResponse response, string userMessage, Guid conversationId)
    {
        // Serialize rather than ToString(): a typed result would print only its type name,
        // while a JsonElement serializes back to its raw JSON.
        var evidence = response.Messages.SelectMany(m => m.Contents).OfType<FunctionResultContent>()
            .Select(r => JsonSerializer.Serialize(r.Result))
            .Append(userMessage);        

        var unsupported = CitationChecker.FindUnsupported(response.Text, evidence);
        if (unsupported.Count > 0)
            logger.LogWarning("Conversation {ConversationId}: reply cites accident numbers not in this turn's tool results or user message: {AccidentNumbers}",
                conversationId,
                string.Join(", ", unsupported));
    }
}

public record ChatRequest([Required] string Message, Guid? ConversationId = null);
public record ChatReply(string Reply, Guid ConversationId);