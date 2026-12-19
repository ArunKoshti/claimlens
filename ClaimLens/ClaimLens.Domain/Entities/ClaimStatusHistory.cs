using ClaimLens.Domain.Enums;

namespace ClaimLens.Domain.Entities;

public class ClaimStatusHistory
{
    public int Id { get; private set; }
    public int ClaimId { get; private set; }
    public ClaimStatus? FromStatus { get; private set; }
    public ClaimStatus ToStatus { get; private set; }
    public DateTimeOffset ChangedAt { get; private set; }
    public string ChangedBy { get; private set; } = null!;
    public string? Reason { get; private set; }

    private ClaimStatusHistory() { }

    internal static ClaimStatusHistory Create(
        ClaimStatus? fromStatus,
        ClaimStatus toStatus,
        DateTimeOffset changedAt,
        string changedBy,
        string? reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(changedBy);

        if (fromStatus is { } from && !Enum.IsDefined(from))
            throw new ArgumentException("From status is not valid.", nameof(fromStatus));
        if (!Enum.IsDefined(toStatus))
            throw new ArgumentException("To status is not valid.", nameof(toStatus));

        return new ClaimStatusHistory
        {
            FromStatus = fromStatus,
            ToStatus = toStatus,
            ChangedAt = changedAt,
            ChangedBy = changedBy.Trim(),
            Reason = reason
        };
    }
}
