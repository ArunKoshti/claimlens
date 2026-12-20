namespace ClaimLens.Claims.Api.Features.Accidents;

public interface IAccidentService
{
    /// <summary>Registers an accident; throws DomainRuleException when a business rule is broken.</summary>
    Task<RegisterAccidentResponse> RegisterAsync(RegisterAccidentRequest request, CancellationToken ct);

    /// <summary>Returns the report, or null when no accident has that number.</summary>
    Task<ReportResponse?> GetReportAsync(string accidentNumber, CancellationToken ct);
}
