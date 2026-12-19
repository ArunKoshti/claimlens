using ClaimLens.Domain.Enums;
using ClaimLens.Domain.Exceptions;

namespace ClaimLens.Domain.Entities;

public class Claim
{
    private static readonly IReadOnlyDictionary<ClaimStatus, ClaimStatus[]> AllowedTransitions =
        new Dictionary<ClaimStatus, ClaimStatus[]>
        {
            [ClaimStatus.Registered] = [ClaimStatus.UnderReview, ClaimStatus.Cancelled],
            [ClaimStatus.UnderReview] = [ClaimStatus.Approved, ClaimStatus.Rejected, ClaimStatus.Cancelled],
            [ClaimStatus.Approved] = [ClaimStatus.Settled],
            [ClaimStatus.Rejected] = [ClaimStatus.Closed],
            [ClaimStatus.Settled] = [],
            [ClaimStatus.Closed] = [],
            [ClaimStatus.Cancelled] = []
        };

    private readonly List<ClaimStatusHistory> _history = [];

    public int Id { get; private set; }
    public string ClaimNumber { get; private set; } = null!;
    public int AccidentId { get; private set; }
    public Accident Accident { get; private set; } = null!;
    public int PolicyId { get; private set; }
    public Policy Policy { get; private set; } = null!;
    public int ClaimantPartyId { get; private set; }
    public ClaimStatus Status { get; private set; }
    public decimal ClaimedAmount { get; private set; }
    public decimal? ApprovedAmount { get; private set; }
    public string DamageNotes { get; private set; } = null!;
    public string? SurveyorNotes { get; private set; }
    public DateTimeOffset FiledAt { get; private set; }
    public int? PreviousClaimId { get; private set; }

    public IReadOnlyCollection<ClaimStatusHistory> History => _history.AsReadOnly();

    private Claim() { }

    public static Claim Create(
        string claimNumber,
        Accident accident,
        Policy policy,
        int claimantPartyId,
        decimal claimedAmount,
        string damageNotes,
        int filingWindowDays,
        DateTimeOffset now,
        string changedBy,
        int? previousClaimId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(claimNumber);
        ArgumentNullException.ThrowIfNull(accident);
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentException.ThrowIfNullOrWhiteSpace(damageNotes);
        ArgumentException.ThrowIfNullOrWhiteSpace(changedBy);

        if (claimantPartyId <= 0)
            throw new ArgumentException("Claimant party id must be positive.", nameof(claimantPartyId));
        if (claimedAmount <= 0)
            throw new ArgumentException("Claimed amount must be greater than zero.", nameof(claimedAmount));
        if (filingWindowDays <= 0)
            throw new ArgumentException("Filing window must be at least one day.", nameof(filingWindowDays));
        if (previousClaimId is <= 0)
            throw new ArgumentException("Previous claim id must be positive when provided.", nameof(previousClaimId));
        if (!policy.Covers(accident.AccidentAt))
            throw new DomainRuleException("The policy does not cover the accident date.");
        if (now < accident.AccidentAt || now > accident.AccidentAt.AddDays(filingWindowDays))
            throw new DomainRuleException(
                $"A claim must be filed within {filingWindowDays} days of the accident.");

        var claim = new Claim
        {
            ClaimNumber = claimNumber.Trim(),
            Accident = accident,
            AccidentId = accident.Id,
            Policy = policy,
            PolicyId = policy.Id,
            ClaimantPartyId = claimantPartyId,
            Status = ClaimStatus.Registered,
            ClaimedAmount = claimedAmount,
            DamageNotes = damageNotes.Trim(),
            FiledAt = now,
            PreviousClaimId = previousClaimId
        };

        claim._history.Add(ClaimStatusHistory.Create(null, ClaimStatus.Registered, now, changedBy, null));
        return claim;
    }

    public void StartReview(string changedBy, DateTimeOffset now) =>
        TransitionTo(ClaimStatus.UnderReview, changedBy, now, null);

    public void Approve(decimal amount, string changedBy, DateTimeOffset now)
    {
        if (amount <= 0 || amount > ClaimedAmount)
            throw new ArgumentException(
                "Approved amount must be greater than zero and not exceed the claimed amount.", nameof(amount));

        TransitionTo(ClaimStatus.Approved, changedBy, now, null);
        ApprovedAmount = amount;
    }

    public void Reject(string reason, string changedBy, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        TransitionTo(ClaimStatus.Rejected, changedBy, now, reason);
    }

    public void Settle(string changedBy, DateTimeOffset now) =>
        TransitionTo(ClaimStatus.Settled, changedBy, now, null);

    public void Close(string changedBy, DateTimeOffset now) =>
        TransitionTo(ClaimStatus.Closed, changedBy, now, null);

    public void Cancel(string reason, string changedBy, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        TransitionTo(ClaimStatus.Cancelled, changedBy, now, reason);
    }

    private void TransitionTo(ClaimStatus to, string changedBy, DateTimeOffset now, string? reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(changedBy);

        if (!AllowedTransitions[Status].Contains(to))
            throw new DomainRuleException($"Cannot move claim from {Status} to {to}");

        _history.Add(ClaimStatusHistory.Create(Status, to, now, changedBy, reason));
        Status = to;
    }

    public void AddSurveyorNotes(string notes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(notes);
        if (Status != ClaimStatus.UnderReview)
            throw new DomainRuleException("Surveyor notes can only be added during review.");
        SurveyorNotes = notes.Trim();
    }
}
