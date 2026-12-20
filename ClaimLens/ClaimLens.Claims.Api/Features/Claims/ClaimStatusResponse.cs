using ClaimLens.Domain.Enums;

namespace ClaimLens.Claims.Api.Features.Claims;

/// <summary>Current state of a claim and the full trail of how it got there.</summary>
/// <param name="PreviousClaimNumber">Set when this claim was re-filed after an earlier one.</param>
/// <param name="ReplacedByClaimNumber">Set when a newer claim replaced this one; the newer claim is the live one.</param>
public record ClaimStatusResponse(
    string ClaimNumber,
    string AccidentNumber,
    ClaimStatus Status,
    decimal ClaimedAmount,
    decimal? ApprovedAmount,
    DateTimeOffset FiledAt,
    string? SurveyorNotes,
    string? LatestReason,
    string? PreviousClaimNumber,
    string? ReplacedByClaimNumber,
    List<ClaimStatusChange> History);

public record ClaimStatusChange(
    ClaimStatus? FromStatus,
    ClaimStatus ToStatus,
    DateTimeOffset ChangedAt,
    string ChangedBy,
    string? Reason);
