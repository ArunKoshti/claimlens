using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;

namespace ClaimLens.Assistant.Api.Controllers;

[ApiController]
[Route("chat")]
public class ChatController(IChatClient chatClient) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<ChatReply>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ChatReply>> Post(ChatRequest request, CancellationToken ct)
    {
        var response = await chatClient.GetResponseAsync(request.Message, cancellationToken: ct);
        return Ok(new ChatReply(response.Text));
    }
}

public record ChatRequest([Required] string Message);
public record ChatReply(string Reply);