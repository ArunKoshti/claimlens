using ClaimLens.Domain.Enums;

namespace ClaimLens.Domain.Entities;

public class Policy
{
    public int Id { get; private set; }
    public string PolicyNumber { get; private set; } = null!;
    public int HolderPartyId { get; private set; }
    public int VehicleId { get; private set; }
    public CoverType CoverType { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }

    private Policy() { }

    public static Policy Create(
        string policyNumber,
        int holderPartyId,
        int vehicleId,
        CoverType coverType,
        DateOnly startDate,
        DateOnly endDate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(policyNumber);

        if (holderPartyId <= 0)
            throw new ArgumentException("Holder party id must be positive.", nameof(holderPartyId));
        if (vehicleId <= 0)
            throw new ArgumentException("Vehicle id must be positive.", nameof(vehicleId));
        if (!Enum.IsDefined(coverType))
            throw new ArgumentException("Cover type is not valid.", nameof(coverType));
        if (endDate < startDate)
            throw new ArgumentException("End date cannot be before start date.", nameof(endDate));

        return new Policy
        {
            PolicyNumber = policyNumber.Trim(),
            HolderPartyId = holderPartyId,
            VehicleId = vehicleId,
            CoverType = coverType,
            StartDate = startDate,
            EndDate = endDate
        };
    }

    /// <summary>True when the accident date falls within StartDate..EndDate (inclusive), using the accident's own offset.</summary>
    public bool Covers(DateTimeOffset accidentAt)
    {
        var date = DateOnly.FromDateTime(accidentAt.DateTime);
        return date >= StartDate && date <= EndDate;
    }
}
