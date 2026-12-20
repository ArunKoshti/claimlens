using ClaimLens.Domain.Enums;

namespace ClaimLens.DataGenerator;

internal sealed record CityInfo(string Name, string State, string StateCode, int[] RtoCodes, string[] Areas, float Weight);

internal sealed record VehicleModelInfo(string Make, string Model, VehicleType Type);

/// <summary>
/// Curated lists for the things Bogus cannot fake well for India: cities with matching
/// state/RTO codes, local areas, and vehicle models sold here.
/// Append to the END of a list if you must change it, and expect affected reports to change.
/// </summary>
internal static class ReferenceData
{
    public static readonly CityInfo[] Cities =
    [
        new("Mumbai", "Maharashtra", "MH", [1, 2, 3, 47], ["Andheri East", "Bandra West", "Powai", "Dadar", "Goregaon", "Chembur"], 14),
        new("Pune", "Maharashtra", "MH", [12, 14], ["Hinjewadi", "Kothrud", "Viman Nagar", "Hadapsar", "Baner", "Shivajinagar"], 10),
        new("Bengaluru", "Karnataka", "KA", [1, 3, 5, 51, 53], ["Koramangala", "Whitefield", "Indiranagar", "Electronic City", "Hebbal", "Jayanagar"], 13),
        new("Delhi", "Delhi", "DL", [3, 4, 8, 9], ["Karol Bagh", "Dwarka", "Lajpat Nagar", "Rohini", "Saket", "Mayur Vihar"], 13),
        new("Chennai", "Tamil Nadu", "TN", [1, 7, 9, 22], ["T. Nagar", "Velachery", "Anna Nagar", "Adyar", "Guindy", "Porur"], 9),
        new("Hyderabad", "Telangana", "TS", [7, 9, 10, 13], ["Gachibowli", "Madhapur", "Kukatpally", "Begumpet", "LB Nagar", "Ameerpet"], 9),
        new("Ahmedabad", "Gujarat", "GJ", [1, 27], ["Navrangpura", "Satellite", "Maninagar", "Bopal", "Vastrapur", "Naroda"], 7),
        new("Kolkata", "West Bengal", "WB", [2, 6, 20], ["Salt Lake", "Park Street", "Howrah Bridge approach", "Behala", "New Town", "Gariahat"], 7),
        new("Jaipur", "Rajasthan", "RJ", [14, 45], ["Malviya Nagar", "Vaishali Nagar", "Mansarovar", "C-Scheme", "Tonk Road", "Sanganer"], 6),
        new("Lucknow", "Uttar Pradesh", "UP", [32], ["Gomti Nagar", "Hazratganj", "Aliganj", "Indira Nagar", "Alambagh", "Chinhat"], 5),
        new("Indore", "Madhya Pradesh", "MP", [9], ["Vijay Nagar", "Palasia", "Rajwada", "Bhawarkua", "AB Road", "Rau"], 4),
        new("Kochi", "Kerala", "KL", [7, 39], ["Edappally", "Kakkanad", "Vyttila", "Fort Kochi", "Kaloor", "Aluva"], 3),
    ];

    public static readonly VehicleModelInfo[] Models =
    [
        new("Maruti Suzuki", "Swift", VehicleType.Car),
        new("Maruti Suzuki", "Baleno", VehicleType.Car),
        new("Maruti Suzuki", "Dzire", VehicleType.Car),
        new("Hyundai", "Creta", VehicleType.Car),
        new("Hyundai", "i20", VehicleType.Car),
        new("Tata", "Nexon", VehicleType.Car),
        new("Tata", "Punch", VehicleType.Car),
        new("Mahindra", "XUV700", VehicleType.Car),
        new("Mahindra", "Scorpio-N", VehicleType.Car),
        new("Honda", "City", VehicleType.Car),
        new("Kia", "Seltos", VehicleType.Car),
        new("Toyota", "Innova Crysta", VehicleType.Car),
        new("Hero", "Splendor Plus", VehicleType.TwoWheeler),
        new("Honda", "Activa 6G", VehicleType.TwoWheeler),
        new("Bajaj", "Pulsar 150", VehicleType.TwoWheeler),
        new("TVS", "Jupiter", VehicleType.TwoWheeler),
        new("Royal Enfield", "Classic 350", VehicleType.TwoWheeler),
        new("Suzuki", "Access 125", VehicleType.TwoWheeler),
        new("Tata", "Ace", VehicleType.Commercial),
        new("Mahindra", "Bolero Pickup", VehicleType.Commercial),
        new("Ashok Leyland", "Dost", VehicleType.Commercial),
        new("Eicher", "Pro 2049", VehicleType.Commercial),
    ];

    /// <summary>Fictional staff handles used as ChangedBy on status changes.</summary>
    public static readonly string[] Officers =
        ["officer.meera", "officer.rahul", "officer.fatima", "surveyor.anand", "surveyor.kavya", "officer.joseph"];

    /// <summary>Generic, made-up hospital names.</summary>
    public static readonly string[] Hospitals =
        ["City Care Hospital", "Sanjeevani Multispeciality", "Lifeline Trauma Centre", "Arogya Nursing Home", "Shanti Memorial Hospital"];

    /// <summary>Letters used in plate series; I and O are skipped as on real plates.</summary>
    public const string PlateLetters = "ABCDEFGHJKLMNPRSTUVWXYZ";
}
