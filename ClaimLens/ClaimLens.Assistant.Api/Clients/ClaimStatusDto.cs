namespace ClaimLens.Assistant.Api.Clients;

public record ClaimStatusDto(
    string ClaimNumber,
    string Status,
    string? LatestReason,
    string? PreviousClaimNumber,
    string? ReplacedByClaimNumber);
