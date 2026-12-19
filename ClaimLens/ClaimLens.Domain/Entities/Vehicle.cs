using ClaimLens.Domain.Enums;

namespace ClaimLens.Domain.Entities;

public class Vehicle
{
    public int Id { get; private set; }
    public string PlateNo { get; private set; } = null!;
    public string Make { get; private set; } = null!;
    public string Model { get; private set; } = null!;
    public int ManufacturingYear { get; private set; }
    public VehicleType VehicleType { get; private set; }
    public int CurrentOwnerPartyId { get; private set; }

    private Vehicle() { }

    public static Vehicle Create(
        string plateNo,
        string make,
        string model,
        int manufacturingYear,
        VehicleType vehicleType,
        int currentOwnerPartyId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plateNo);
        ArgumentException.ThrowIfNullOrWhiteSpace(make);
        ArgumentException.ThrowIfNullOrWhiteSpace(model);

        if (manufacturingYear < 1900)
            throw new ArgumentException("Manufacturing year is not valid.", nameof(manufacturingYear));
        if (!Enum.IsDefined(vehicleType))
            throw new ArgumentException("Vehicle type is not valid.", nameof(vehicleType));
        if (currentOwnerPartyId <= 0)
            throw new ArgumentException("Owner party id must be positive.", nameof(currentOwnerPartyId));

        return new Vehicle
        {
            PlateNo = plateNo.Trim().ToUpperInvariant(),
            Make = make.Trim(),
            Model = model.Trim(),
            ManufacturingYear = manufacturingYear,
            VehicleType = vehicleType,
            CurrentOwnerPartyId = currentOwnerPartyId
        };
    }
}
