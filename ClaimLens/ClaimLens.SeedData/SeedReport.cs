using ClaimLens.Domain.Enums;

namespace ClaimLens.SeedData;

// The JSON contract between ClaimLens.DataGenerator (writes) and the Claims.Api seeder (reads).
// One file per accident report. Records point at each other by natural keys
// (phone, plate, policy number, claim number), never by database ids.

public sealed record SeedReport(
    string AccidentNumber,
    DateTimeOffset AccidentAt,
    DateTimeOffset ReportedAt,
    string City,
    string State,
    string Area,
    string Scenario,                 // metadata lfor evals/RAG tests; not stored on Accident
    string Description,
    string? PoliceReportSummary,
    IReadOnlyList<SeedParty> Parties,
    IReadOnlyList<SeedVehicle> Vehicles,
    IReadOnlyList<SeedInvolvement> Involvements,
    SeedPolicy Policy,
    IReadOnlyList<SeedClaim> Claims);

/// <summary>Natural key: Phone. The same party can appear in several reports (repeat claimant, repeat witness).</summary>
public sealed record SeedParty(
    string FullName,
    string Phone,
    string City,
    string? DrivingLicenceNo,
    DateOnly? DrivingLicenceValidUntil);

/// <summary>Natural key: PlateNo.</summary>
public sealed record SeedVehicle(
    string PlateNo,
    string Make,
    string Model,
    int ManufacturingYear,
    VehicleType VehicleType,
    string OwnerPhone);

/// <summary>Becomes an AccidentParty row.</summary>
public sealed record SeedInvolvement(
    string PartyPhone,
    PartyRole Role,
    string? VehiclePlate,
    string? InjuryNotes,
    string? Statement);

/// <summary>Natural key: PolicyNumber. Always insures the claimant's vehicle in this accident.</summary>
public sealed record SeedPolicy(
    string PolicyNumber,
    string HolderPhone,
    string VehiclePlate,
    CoverType CoverType,
    DateOnly StartDate,
    DateOnly EndDate);

public sealed record SeedClaim(
    string ClaimNumber,
    string ClaimantPhone,
    decimal ClaimedAmount,
    string DamageNotes,
    DateTimeOffset FiledAt,
    decimal? ApprovedAmount,
    string? SurveyorNotes,
    string? PreviousClaimNumber,
    IReadOnlyList<SeedStatusChange> StatusChanges);   // first entry is always Registered at FiledAt

public sealed record SeedStatusChange(
    ClaimStatus To,
    DateTimeOffset At,
    string ChangedBy,
    string? Reason);
