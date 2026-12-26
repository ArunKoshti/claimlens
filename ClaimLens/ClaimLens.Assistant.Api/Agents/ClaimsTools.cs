using System.ComponentModel;
using System.Diagnostics;
using System.Text.RegularExpressions;
using ClaimLens.Assistant.Api.Clients;

namespace ClaimLens.Assistant.Api.Agents;

public record GetReportResult(bool Found, string? Message, ReportDto? Report);

public record GetClaimStatusResult(bool Found, string? Message, ClaimStatusDto? Claim);

public partial class ClaimsTools(ClaimsApiClient claimsApi, ILogger<ClaimsTools> logger)
{
    [GeneratedRegex(@"^CL-\d{6}-\d{3}$")]
    private static partial Regex ClaimNumberFormat();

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
        var started = Stopwatch.GetTimestamp();
        accidentNumber = accidentNumber.Trim().ToUpperInvariant();

        GetReportResult result;
        string outcome;

        if (!AccidentNumberFormat().IsMatch(accidentNumber))
        {
            outcome = "InvalidFormat";
            result = new GetReportResult(false,
                $"'{accidentNumber}' is not a valid accident number. The format is AR-NNNNNN-NNN, e.g. AR-202601-001.",
                null);
        }
        else if (await claimsApi.GetReportAsync(accidentNumber, ct) is { } report)
        {
            outcome = "Found";
            result = new GetReportResult(true, null, report);
        }
        else
        {
            outcome = "NotFound";
            result = new GetReportResult(false, $"No report exists with number {accidentNumber}.", null);
        }

        LogToolCall("get_report", accidentNumber, outcome, started);
        return result;
    }

    [Description("Looks up the current status of a claim by its claim number. " +
                "Returns the status, the latest reason (e.g. for a rejection or cancellation) and, if any, " +
                "the previous claim it re-filed and the newer claim that replaced it, " +
                "or Found = false with a message if the number is malformed or no claim exists. " +
                "Use this whenever the user asks about a specific claim's status; do not guess.")]
    public async Task<GetClaimStatusResult> GetClaimStatusAsync(
        [Description("The claim number, in the format CL-YYMMDD-NNN (CL, six digits, three digits), e.g. CL-260613-001.")] string claimNumber,
        CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        claimNumber = claimNumber.Trim().ToUpperInvariant();

        GetClaimStatusResult result;
        string outcome;

        if (!ClaimNumberFormat().IsMatch(claimNumber))
        {
            outcome = "InvalidFormat";
            result = new GetClaimStatusResult(false,
                $"'{claimNumber}' is not a valid claim number. The format is CL-YYMMDD-NNN, e.g. CL-260613-001.",
                null);
        }
        else if (await claimsApi.GetClaimStatusAsync(claimNumber, ct) is { } claim)
        {
            outcome = "Found";
            result = new GetClaimStatusResult(true, null, claim);
        }
        else
        {
            outcome = "NotFound";
            result = new GetClaimStatusResult(false, $"No claim exists with number {claimNumber}.", null);
        }

        LogToolCall("get_claim_status", claimNumber, outcome, started);
        return result;
    }

    // Logs only the tool, the number asked for, the outcome and the timing; never the result (personal data).
    private void LogToolCall(string toolName, string number, string outcome, long startedTimestamp) =>
        logger.LogInformation(
            "Tool call {ToolName} for {Number} finished with {Outcome} in {DurationMs} ms",
            toolName, number, outcome, Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds);
}