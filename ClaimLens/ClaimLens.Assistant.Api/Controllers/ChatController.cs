using Microsoft.Agents.AI;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace ClaimLens.Assistant.Api.Controllers;

[ApiController]
[Route("chat")]
public class ChatController(AIAgent agent) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<ChatReply>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ChatReply>> Post(ChatRequest request, CancellationToken ct)
    {
        var response = await agent.RunAsync(request.Message, cancellationToken: ct);
        return Ok(new ChatReply(response.Text));
    }
}

public record ChatRequest([Required] string Message);
public record ChatReply(string Reply);