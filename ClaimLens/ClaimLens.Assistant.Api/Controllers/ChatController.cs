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
        AgentSession? agentSession = null;
        Guid convo_id;

        if (request.ConversationId is null)
        {
            convo_id = Guid.NewGuid();
            agentSession = await agent.CreateSessionAsync(ct);
        }
        else
        {
            convo_id = request.ConversationId.Value;
            agentSession = await conversation.GetAsync(request.ConversationId.Value, ct);

            if (agentSession == null)
                return NotFound(new ChatReply("Conversation not found or expired. Start a new one.", convo_id));
        }

        var response = await agent.RunAsync(request.Message, agentSession, cancellationToken: ct);

        await conversation.SaveAsync(convo_id, agentSession, ct);

        return Ok(new ChatReply(response.Text, convo_id));
    }
}

public record ChatRequest([Required] string Message, Guid? ConversationId = null);
public record ChatReply(string Reply, Guid ConversationId);