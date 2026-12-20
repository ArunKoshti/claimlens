using ClaimLens.Domain.Enums;

namespace ClaimLens.Claims.Api.Features.Accidents;

public record ReportResponse(
    string AccidentNumber,
    DateTimeOffset AccidentAt,
    DateTimeOffset ReportedAt,
    string City,
    string State,
    string Area,
    string Description,
    string? PoliceReportSummary,
    List<ReportParty> Parties,
    List<ReportVehicle> Vehicles,
    List<ReportClaim> Claims);

public record ReportParty(
    string FullName,
    string Phone,
    PartyRole Role,
    string? VehiclePlate,
    string? InjuryNotes,
    string? Statement);

public record ReportVehicle(string PlateNo, string Make, string Model, int ManufacturingYear, VehicleType VehicleType);

public record ReportClaim(string ClaimNumber, ClaimStatus Status, decimal ClaimedAmount, decimal? ApprovedAmount);

public record RegisterAccidentResponse(string AccidentNumber, DateTimeOffset ReportedAt);
