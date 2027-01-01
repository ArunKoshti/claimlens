using System.ComponentModel;
using System.Diagnostics;
using System.Text.RegularExpressions;
using ClaimLens.Assistant.Api.Clients;
using ClaimLens.Assistant.Api.Search;

namespace ClaimLens.Assistant.Api.Agents;

public record GetReportResult(bool Found, string? Message, ReportDto? Report);

public record GetClaimStatusResult(bool Found, string? Message, ClaimStatusDto? Claim);

public record SearchReportsResult(bool Found, string? Message, IReadOnlyList<ReportSearchHit> Hits);

public partial class ClaimsTools(ClaimsApiClient claimsApi, ReportSearchService reportSearch, ILogger<ClaimsTools> logger)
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
        [Description("The accident number, in the format AR-YYMMDD-NNN (AR, six digits, three digits), e.g. AR-260601-001.")] string accidentNumber,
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
                    $"'{accidentNumber}' is not a valid accident number. The format is AR-YYMMDD-NNN, e.g. AR-260601-001.",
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
        catch (Exception ex) when (!ct.IsCancellationRequested)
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
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            LogToolCall("get_claim_status", claimNumber, "Error", started, ex);
            throw;
        }

        LogToolCall("get_claim_status", claimNumber, outcome, started);
        return result;
    }

    [Description("Searches accident reports when the user has no accident number (AR-...) but describes an accident " +
            "or gives a police FIR number. Returns the nearest matching report excerpts: each hit has the report's accident " +
            "number (ReportId), section, city, accident date and text. These are only the nearest matches and may " +
            "not be relevant, so check each hit against what the user described and say so if none fit. " +
            "For an FIR number, only a hit whose text contains that exact number is a match. " +
            "To get a report's full details or its claims, call get_report with a hit's ReportId. " +
            "Returns Found = false with a message if nothing matches. Do not use this when the user gave an AR or CL number.")]    
    public async Task<SearchReportsResult> SearchReportsAsync(
        [Description("What the user described, in their own words: e.g. place, road, vehicles, damage, what happened. " +
                    "Keep any identifiers the user gave, such as a police FIR number.")] 
        string query,
        [Description("Optional city filter. Must be one of: " + ReportSearchService.CityNames + ". " +
                    "Leave empty if the user did not mention a city.")] 
        string? city = null,
        [Description("Optional earliest accident date, inclusive, as yyyy-MM-dd (India time). Leave empty if not given.")] 
        DateOnly? from = null,
        [Description("Optional latest accident date, inclusive, as yyyy-MM-dd (India time). Leave empty if not given.")] 
        DateOnly? to = null,
        CancellationToken ct = default)
    {
        var started = Stopwatch.GetTimestamp();

        SearchReportsResult result;
        string outcome;

        try
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                outcome = "EmptyQuery";
                result = new SearchReportsResult(false, "The search query is empty. Describe the accident to search for.", []);
            }
            else if (from > to)
            {
                outcome = "InvalidDateRange";
                result = new SearchReportsResult(false, "'from' is after 'to'. Give the earlier date as 'from'.", []);
            }
            else
            {
                var hits = await reportSearch.SearchAsync(query, city, from, to, ct);
                if (hits.Count > 0)
                {
                    outcome = "Found";
                    result = new SearchReportsResult(true, null, hits);
                }
                else
                {
                    outcome = "NotFound";
                    result = new SearchReportsResult(false, "No reports matched that description and filters.", []);
                }
            }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            LogSearch("Error", 0, started, ex);
            throw;
        }

        LogSearch(outcome, result.Hits.Count, started);
        return result;
    }

    // Logs only the outcome, hit count and timing; never the query (it may contain names) or the results.
    private void LogSearch(string outcome, int hitCount, long startedTimestamp, Exception? error = null)
    {
        var durationMs = Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds;
        const string template = "Tool call search_reports finished with {Outcome}, {HitCount} hits in {DurationMs} ms";

        if (error is null)
            logger.LogInformation(template, outcome, hitCount, durationMs);
        else
            logger.LogError(error, template, outcome, hitCount, durationMs);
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