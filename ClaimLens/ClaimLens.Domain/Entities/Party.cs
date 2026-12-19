namespace ClaimLens.Domain.Entities;

public class Party
{
    public int Id { get; private set; }
    public string FullName { get; private set; } = null!;
    public string Phone { get; private set; } = null!;
    public string City { get; private set; } = null!;
    public string? DrivingLicenceNo { get; private set; }
    public DateOnly? DrivingLicenceValidUntil { get; private set; }

    private Party() { }

    public static Party Create(
        string fullName,
        string phone,
        string city,
        string? drivingLicenceNo = null,
        DateOnly? drivingLicenceValidUntil = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(phone);
        ArgumentException.ThrowIfNullOrWhiteSpace(city);

        if (drivingLicenceNo is not null && string.IsNullOrWhiteSpace(drivingLicenceNo))
            throw new ArgumentException("Driving licence number cannot be blank when provided.", nameof(drivingLicenceNo));

        return new Party
        {
            FullName = fullName.Trim(),
            Phone = phone.Trim(),
            City = city.Trim(),
            DrivingLicenceNo = drivingLicenceNo?.Trim(),
            DrivingLicenceValidUntil = drivingLicenceValidUntil
        };
    }
}
