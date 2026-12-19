using ClaimLens.Domain.Enums;

namespace ClaimLens.Domain.Entities;

public class AccidentParty
{
    public int Id { get; private set; }
    public int AccidentId { get; private set; }
    public int PartyId { get; private set; }
    public PartyRole Role { get; private set; }
    public int? VehicleId { get; private set; }
    public string? InjuryNotes { get; private set; }
    public string? Statement { get; private set; }

    private AccidentParty() { }

    /// <summary>
    /// AccidentId is not a parameter: the row is added through <see cref="Accident.AddParty"/>,
    /// which owns the relationship.
    /// </summary>
    public static AccidentParty Create(
        int partyId,
        PartyRole role,
        int? vehicleId = null,
        string? injuryNotes = null,
        string? statement = null)
    {
        if (partyId <= 0)
            throw new ArgumentException("Party id must be positive.", nameof(partyId));
        if (!Enum.IsDefined(role))
            throw new ArgumentException("Party role is not valid.", nameof(role));
        if (vehicleId is <= 0)
            throw new ArgumentException("Vehicle id must be positive when provided.", nameof(vehicleId));

        return new AccidentParty
        {
            PartyId = partyId,
            Role = role,
            VehicleId = vehicleId,
            InjuryNotes = injuryNotes,
            Statement = statement
        };
    }
}
