using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimLens.Domain.Entities;
using ClaimLens.Domain.Enums;
using ClaimLens.SeedData;
using Microsoft.EntityFrameworkCore;

namespace ClaimLens.Claims.Api.Data.Seeding;

/// <summary>
/// Loads data/reports/*.json into an EMPTY database, going through the domain factories so every
/// lifecycle rule is checked. Wired in with UseAsyncSeeding, so it runs after MigrateAsync.
/// </summary>
public static class ReportSeeder
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static async Task SeedAsync(DbContext context, string reportsPath, int filingWindowDays, CancellationToken ct)
    {
        var db = (ClaimsDbContext)context;

        if (await db.Accidents.AnyAsync(ct))
            return;                                   // already seeded (or real data): never seed twice
        if (!Directory.Exists(reportsPath))
            return;                                   // no data folder: start empty

        var reports = Directory.GetFiles(reportsPath, "AR-*.json")
            .Order(StringComparer.Ordinal)
            .Select(f => JsonSerializer.Deserialize<SeedReport>(File.ReadAllText(f), Json)
                         ?? throw new InvalidOperationException($"Empty seed file: {f}"))
            .ToList();
        if (reports.Count == 0)
            return;

        // MigrateAsync (EF 9+) already runs this callback inside its own transaction and migration lock,
        // so a failed seed rolls back as a whole. Opening our own transaction here would throw.
        await SeedAllAsync(db, reports, filingWindowDays, ct);
    }

    private static async Task SeedAllAsync(ClaimsDbContext db, List<SeedReport> reports, int filingWindowDays, CancellationToken ct)
    {
        // 1. Parties (natural key: phone). The same person can appear in several reports.
        var parties = reports.SelectMany(r => r.Parties)
            .DistinctBy(p => p.Phone)
            .ToDictionary(p => p.Phone, p => Party.Create(p.FullName, p.Phone, p.City, p.DrivingLicenceNo, p.DrivingLicenceValidUntil));
        db.Parties.AddRange(parties.Values);
        await db.SaveChangesAsync(ct);                // ids exist from here on

        // 2. Vehicles (natural key: plate)
        var vehicles = reports.SelectMany(r => r.Vehicles)
            .DistinctBy(v => v.PlateNo)
            .ToDictionary(v => v.PlateNo, v => Vehicle.Create(
                v.PlateNo, v.Make, v.Model, v.ManufacturingYear, v.VehicleType, parties[v.OwnerPhone].Id));
        db.Vehicles.AddRange(vehicles.Values);
        await db.SaveChangesAsync(ct);

        // 3. Policies
        var policies = reports.Select(r => r.Policy)
            .ToDictionary(p => p.PolicyNumber, p => Policy.Create(
                p.PolicyNumber, parties[p.HolderPhone].Id, vehicles[p.VehiclePlate].Id, p.CoverType, p.StartDate, p.EndDate));
        db.Policies.AddRange(policies.Values);
        await db.SaveChangesAsync(ct);

        // 4. Accidents with their parties
        var accidents = new Dictionary<string, Accident>();
        foreach (var r in reports)
        {
            var accident = Accident.Create(r.AccidentNumber, r.AccidentAt, r.ReportedAt, r.City, r.State, r.Area,
                r.Description, r.PoliceReportSummary);
            foreach (var i in r.Involvements)
                accident.AddParty(parties[i.PartyPhone].Id, i.Role,
                    i.VehiclePlate is null ? null : vehicles[i.VehiclePlate].Id, i.InjuryNotes, i.Statement);
            accidents[r.AccidentNumber] = accident;
        }
        db.Accidents.AddRange(accidents.Values);
        await db.SaveChangesAsync(ct);

        // 5. Claims. Re-filed claims point at an earlier claim's id, so first claims are saved first.
        var claimRows = reports
            .SelectMany(r => r.Claims.Select(c => (Report: r, Claim: c)))
            .ToList();
        var claims = new Dictionary<string, Claim>();
        foreach (var pass in new[] { false, true })
        {
            foreach (var (report, seed) in claimRows.Where(x => (x.Claim.PreviousClaimNumber is not null) == pass))
            {
                var claim = Claim.Create(
                    seed.ClaimNumber,
                    accidents[report.AccidentNumber],
                    policies[report.Policy.PolicyNumber],
                    parties[seed.ClaimantPhone].Id,
                    seed.ClaimedAmount,
                    seed.DamageNotes,
                    filingWindowDays,
                    seed.FiledAt,
                    seed.StatusChanges[0].ChangedBy,
                    seed.PreviousClaimNumber is null ? null : claims[seed.PreviousClaimNumber].Id);
                Replay(claim, seed);
                claims[seed.ClaimNumber] = claim;
                db.Claims.Add(claim);
            }
            await db.SaveChangesAsync(ct);
        }

        // 6. Daily counters, so the first accident registered through the API does not reuse AR-...-001.
        db.DailyCounters.AddRange(
            reports.Select(r => r.AccidentNumber)
                .Concat(claims.Keys)
                .Select(ParseNumber)
                .GroupBy(n => (n.Prefix, n.Date))
                .Select(g => new DailyCounter { Prefix = g.Key.Prefix, Date = g.Key.Date, LastValue = g.Max(n => n.Value) }));
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Replays history through the domain methods: an impossible path throws DomainRuleException.</summary>
    private static void Replay(Claim claim, SeedClaim seed)
    {
        foreach (var change in seed.StatusChanges.Skip(1))   // [0] is Registered, done by Claim.Create
        {
            switch (change.To)
            {
                case ClaimStatus.UnderReview:
                    claim.StartReview(change.ChangedBy, change.At);
                    if (seed.SurveyorNotes is not null)
                        claim.AddSurveyorNotes(seed.SurveyorNotes);   // only allowed during review
                    break;
                case ClaimStatus.Approved:
                    claim.Approve(seed.ApprovedAmount ?? throw new InvalidOperationException($"{seed.ClaimNumber}: approved without amount"),
                        change.ChangedBy, change.At);
                    break;
                case ClaimStatus.Rejected:
                    claim.Reject(change.Reason!, change.ChangedBy, change.At);
                    break;
                case ClaimStatus.Settled:
                    claim.Settle(change.ChangedBy, change.At);
                    break;
                case ClaimStatus.Closed:
                    claim.Close(change.ChangedBy, change.At);
                    break;
                case ClaimStatus.Cancelled:
                    claim.Cancel(change.Reason!, change.ChangedBy, change.At);
                    break;
                default:
                    throw new InvalidOperationException($"{seed.ClaimNumber}: unexpected status {change.To}");
            }
        }
    }

    /// <summary>"AR-260613-002" → ("AR", 2026-06-13, 2)</summary>
    private static (string Prefix, DateOnly Date, int Value) ParseNumber(string number)
    {
        var parts = number.Split('-');
        return (parts[0], DateOnly.ParseExact(parts[1], "yyMMdd", CultureInfo.InvariantCulture), int.Parse(parts[2], CultureInfo.InvariantCulture));
    }
}
