namespace ClaimLens.Claims.Api.Features.Claims;

public interface IClaimService
{
    /// <summary>Returns the claim's status and history, or null when no claim has that number.</summary>
    Task<ClaimStatusResponse?> GetStatusAsync(string claimNumber, CancellationToken ct);
}
