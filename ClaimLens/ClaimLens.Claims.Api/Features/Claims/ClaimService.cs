using ClaimLens.Claims.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace ClaimLens.Claims.Api.Features.Claims;

public class ClaimService(ClaimsDbContext db) : IClaimService
{
    public async Task<ClaimStatusResponse?> GetStatusAsync(string claimNumber, CancellationToken ct)
    {
        var claim = await db.Claims.AsNoTracking()
            .Where(c => c.ClaimNumber == claimNumber)
            .Select(c => new
            {
                c.ClaimNumber,
                AccidentNumber = c.Accident.AccidentNumber,
                c.Status,
                c.ClaimedAmount,
                c.ApprovedAmount,
                c.FiledAt,
                c.SurveyorNotes,
                PreviousClaimNumber = db.Claims
                    .Where(p => p.Id == c.PreviousClaimId)
                    .Select(p => p.ClaimNumber)
                    .FirstOrDefault(),
                ReplacedByClaimNumber = db.Claims
                    .Where(n => n.PreviousClaimId == c.Id)
                    .OrderByDescending(n => n.FiledAt)
                    .Select(n => n.ClaimNumber)
                    .FirstOrDefault(),
                History = c.History
                    .OrderBy(h => h.ChangedAt).ThenBy(h => h.Id)
                    .Select(h => new ClaimStatusChange(h.FromStatus, h.ToStatus, h.ChangedAt, h.ChangedBy, h.Reason))
                    .ToList(),
            })
            .FirstOrDefaultAsync(ct);

        if (claim is null)
            return null;

        var latestReason = claim.History.LastOrDefault(h => h.Reason is not null)?.Reason;

        return new ClaimStatusResponse(claim.ClaimNumber, claim.AccidentNumber, claim.Status, claim.ClaimedAmount,
            claim.ApprovedAmount, claim.FiledAt, claim.SurveyorNotes, latestReason, claim.PreviousClaimNumber, claim.ReplacedByClaimNumber, claim.History);
    }
}
