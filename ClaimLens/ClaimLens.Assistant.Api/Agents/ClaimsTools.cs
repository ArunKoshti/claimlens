using System.ComponentModel;
using System.Text.RegularExpressions;
using ClaimLens.Assistant.Api.Clients;

namespace ClaimLens.Assistant.Api.Agents;

public record GetReportResult(bool Found, string? Message, ReportDto? Report);

public partial class ClaimsTools(ClaimsApiClient claimsApi)
{
    [GeneratedRegex(@"^AR-\d{6}-\d{3}$")]
    private static partial Regex AccidentNumberFormat();

    [Description("Looks up the full report for an accident claim by its accident number. " +
                "Returns the report (parties, status and details) when found, or Found = false with a message " +
                "if the number is malformed or no report exists. " +
                "Use this whenever the user asks about a specific accident or claim; do not guess report contents.")]
    public async Task<GetReportResult> GetReportAsync(
        [Description("The accident number, in the format AR-NNNNNN-NNN (AR, six digits, three digits), e.g. AR-202601-001.")] string accidentNumber,
        CancellationToken ct)
    {
        accidentNumber = accidentNumber.Trim().ToUpperInvariant();

        if (!AccidentNumberFormat().IsMatch(accidentNumber))
            return new GetReportResult(false,
                $"'{accidentNumber}' is not a valid accident number. The format is AR-NNNNNN-NNN, e.g. AR-202601-001.",
                null);

        var report = await claimsApi.GetReportAsync(accidentNumber, ct);

        if (report is null)
            return new GetReportResult(false, $"No report exists with number {accidentNumber}.", null);

        return new GetReportResult(true, null, report);
    }
}