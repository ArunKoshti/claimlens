using ClaimLens.Domain.Enums;
using ClaimLens.Domain.Exceptions;

namespace ClaimLens.Domain.Entities;

public class Accident
{
    private readonly List<AccidentParty> _parties = [];

    public int Id { get; private set; }
    public string AccidentNumber { get; private set; } = null!;
    public DateTimeOffset AccidentAt { get; private set; }
    public DateTimeOffset ReportedAt { get; private set; }
    public string City { get; private set; } = null!;
    public string State { get; private set; } = null!;
    public string Area { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public string? PoliceReportSummary { get; private set; }

    public IReadOnlyCollection<AccidentParty> Parties => _parties.AsReadOnly();

    private Accident() { }

    public static Accident Create(
        string accidentNumber,
        DateTimeOffset accidentAt,
        DateTimeOffset reportedAt,
        string city,
        string state,
        string area,
        string description,
        string? policeReportSummary = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accidentNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(city);
        ArgumentException.ThrowIfNullOrWhiteSpace(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(area);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        if (reportedAt < accidentAt)
            throw new ArgumentException("An accident cannot be reported before it happened.", nameof(reportedAt));

        return new Accident
        {
            AccidentNumber = accidentNumber.Trim(),
            AccidentAt = accidentAt,
            ReportedAt = reportedAt,
            City = city.Trim(),
            State = state.Trim(),
            Area = area.Trim(),
            Description = description.Trim(),
            PoliceReportSummary = policeReportSummary
        };
    }

    public AccidentParty AddParty(
        int partyId,
        PartyRole role,
        int? vehicleId = null,
        string? injuryNotes = null,
        string? statement = null)
    {
        var party = AccidentParty.Create(partyId, role, vehicleId, injuryNotes, statement);

        if (_parties.Any(p => p.PartyId == partyId && p.Role == role))
            throw new DomainRuleException(
                $"The same person is listed more than once as {role} in this accident report. " +
                "Please list each person only once per role.");

        _parties.Add(party);
        return party;
    }
}
