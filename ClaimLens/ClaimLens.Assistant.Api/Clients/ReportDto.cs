namespace ClaimLens.Assistant.Api.Clients;

public record ReportDto(
    string AccidentNumber, DateTimeOffset AccidentAt, DateTimeOffset ReportedAt,
    string City, string State, string Area, string Description,
    string? PoliceReportSummary,
    List<ReportPartyDto> Parties,
    List<ReportVehicleDto> Vehicles,
    List<ReportClaimDto> Claims);

public record ReportPartyDto(
    string FullName,
    string Role,
    string? VehiclePlate,
    string? InjuryNotes,
    string? Statement);

public record ReportVehicleDto(string PlateNo, string Make, string Model, int ManufacturingYear, string VehicleType);

public record ReportClaimDto(string ClaimNumber, string Status, decimal ClaimedAmount, decimal? ApprovedAmount);