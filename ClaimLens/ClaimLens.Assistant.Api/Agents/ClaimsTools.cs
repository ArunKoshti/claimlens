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

    [Description("Gets the full accident report by accident number (AR-YYMMDD-NNN). Not for CL- numbers. " +
            "Returns the location, description, parties, vehicles, and each claim's number, status, " +
            "claimed amount and approved amount. " +
            "Does NOT return the reason for a rejection or cancellation, or any replacement claim: " +
            "for those, call get_claim_status with the claim number from this report. " +
            "Returns Found = false with a message if the number is malformed or no report exists.")]
    public async Task<GetReportResult> GetReportAsync(
        [Description("The accident number, in the format AR-NNNNNN-NNN (AR, six digits, three digits), e.g. AR-202601-001.")] string accidentNumber,
        CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        accidentNumber = accidentNumber.Trim().ToUpperInvariant();

        GetReportResult result;
        string outcome;

        try
        {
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
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogToolCall("get_report", accidentNumber, "Error", started, ex);
            throw;
        }

        LogToolCall("get_report", accidentNumber, outcome, started);
        return result;
    }

    [Description("Looks up the current status of a claim by its claim number (CL-...). " +
                "Returns the status, the latest reason (e.g. why it was rejected or cancelled) and, if any, " +
                "the previous claim it re-filed and the newer claim that replaced it, " +
                "or Found = false with a message if the number is malformed or no claim exists. " +
                "Use this when the user asks about a claim's status, why it was rejected or cancelled, or whether " +
                "it was replaced. Do not guess.")]
    public async Task<GetClaimStatusResult> GetClaimStatusAsync(
        [Description("The claim number, in the format CL-YYMMDD-NNN (CL, six digits, three digits), e.g. CL-260613-001. " +
                    "Use a number the user gave or one returned by get_report; do not ask the user for a number you already have.")] string claimNumber,
        CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        claimNumber = claimNumber.Trim().ToUpperInvariant();

        GetClaimStatusResult result;
        string outcome;

        try
        {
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
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogToolCall("get_claim_status", claimNumber, "Error", started, ex);
            throw;
        }

        LogToolCall("get_claim_status", claimNumber, outcome, started);
        return result;
    }

    // Logs only the tool, the number asked for, the outcome and the timing; never the result (personal data).
    private void LogToolCall(string toolName, string number, string outcome, long startedTimestamp, Exception? error = null)
    {
        var durationMs = Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds;
        const string template = "Tool call {ToolName} for {Number} finished with {Outcome} in {DurationMs} ms";

        if (error is null)
            logger.LogInformation(template, toolName, number, outcome, durationMs);
        else
            logger.LogError(error, template, toolName, number, outcome, durationMs);
    }
}