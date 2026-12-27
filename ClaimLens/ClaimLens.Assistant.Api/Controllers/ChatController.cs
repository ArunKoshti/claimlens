using ClaimLens.Assistant.Api.Conversations;
using Microsoft.Agents.AI;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace ClaimLens.Assistant.Api.Controllers;

[ApiController]
[Route("chat")]
public class ChatController(AIAgent agent, IConversationStore conversation) : ControllerBase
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

        await conversation.SaveAsync(conversationId, agentSession, ct);

        return Ok(new ChatReply(response.Text, conversationId));
    }
}

public record ChatRequest([Required] string Message, Guid? ConversationId = null);
public record ChatReply(string Reply, Guid ConversationId);