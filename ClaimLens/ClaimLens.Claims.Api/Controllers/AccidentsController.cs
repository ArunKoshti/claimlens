using ClaimLens.Claims.Api.Features.Accidents;
using Microsoft.AspNetCore.Mvc;

namespace ClaimLens.Claims.Api.Controllers;

[ApiController]
[Route("api/accidents")]
public class AccidentsController(IAccidentService accidents) : ControllerBase
{
    /// <summary>Registers an accident report against a policy, creating any parties and vehicles not yet known.</summary>
    /// <remarks>
    /// Parties are matched by phone and vehicles by plate number. The policy's insured vehicle must be
    /// referenced by at least one party's <c>VehiclePlate</c>.
    /// </remarks>
    /// <response code="201">The accident was registered.</response>
    /// <response code="400">The request failed validation.</response>
    /// <response code="422">A business rule was broken (unknown policy, policy vehicle not involved, ...).</response>
    [HttpPost]
    [ProducesResponseType<RegisterAccidentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RegisterAccident(RegisterAccidentRequest request, CancellationToken ct)
    {
        var response = await accidents.RegisterAsync(request, ct);
        return CreatedAtAction(nameof(GetReport), new { accidentNumber = response.AccidentNumber }, response);
    }

    /// <summary>Gets an accident report with its parties, vehicles and claims.</summary>
    /// <param name="accidentNumber">The accident number, e.g. AR-260613-002.</param>
    /// <response code="200">The report.</response>
    /// <response code="404">No accident with that number exists.</response>
    [HttpGet("{accidentNumber}")]
    [ProducesResponseType<ReportResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetReport(string accidentNumber, CancellationToken ct)
    {
        var report = await accidents.GetReportAsync(accidentNumber, ct);
        return report is null ? NotFound() : Ok(report);
    }
}
