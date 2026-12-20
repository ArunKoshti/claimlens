using System.ComponentModel.DataAnnotations;
using ClaimLens.Domain.Enums;

namespace ClaimLens.Claims.Api.Features.Accidents;

public record RegisterAccidentRequest(
    DateTimeOffset AccidentAt,
    [Required, MaxLength(100)] string City,
    [Required, MaxLength(100)] string State,
    [Required, MaxLength(200)] string Area,
    [Required] string Description,
    string? PoliceReportSummary,
    [Required, MaxLength(50)] string PolicyNumber,
    [Required, MinLength(1)] List<RegisterVehicle> Vehicles,
    [Required, MinLength(1)] List<RegisterParty> Parties);

public record RegisterVehicle(
    [Required, MaxLength(15)] string PlateNo,
    [Required, MaxLength(100)] string Make,
    [Required, MaxLength(100)] string Model,
    [Range(1900, 2200)] int ManufacturingYear,
    [EnumDataType(typeof(VehicleType))] VehicleType VehicleType,
    [Required, MaxLength(20)] string OwnerPhone);

public record RegisterParty(
    [Required, MaxLength(200)] string FullName,
    [Required, MaxLength(20)] string Phone,
    [Required, MaxLength(100)] string City,
    [MaxLength(30)] string? DrivingLicenceNo,
    DateOnly? DrivingLicenceValidUntil,
    [EnumDataType(typeof(PartyRole))] PartyRole Role,
    [MaxLength(15)] string? VehiclePlate,
    string? InjuryNotes,
    string? Statement);
