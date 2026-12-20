using ClaimLens.Claims.Api.Features.Claims;
using Microsoft.AspNetCore.Mvc;

namespace ClaimLens.Claims.Api.Controllers;

[ApiController]
[Route("api/claims")]
public class ClaimsController(IClaimService claims) : ControllerBase
{
    /// <summary>Gets a claim's current status, amounts, latest reason and full status history.</summary>
    /// <param name="claimNumber">The claim number, e.g. CL-260613-001.</param>
    /// <response code="200">The claim status.</response>
    /// <response code="404">No claim with that number exists.</response>
    [HttpGet("{claimNumber}")]
    [ProducesResponseType<ClaimStatusResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetClaimStatus(string claimNumber, CancellationToken ct)
    {
        var status = await claims.GetStatusAsync(claimNumber, ct);
        return status is null ? NotFound() : Ok(status);
    }
}
