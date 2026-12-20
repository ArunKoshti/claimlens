using ClaimLens.Claims.Api.Data;
using ClaimLens.Domain.Entities;
using ClaimLens.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ClaimLens.Claims.Api.Features.Accidents;

public class AccidentService(
    ClaimsDbContext db,
    DailyNumberGenerator numbers,
    TimeProvider timeProvider) : IAccidentService
{
    private static readonly TimeZoneInfo India = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");

    public async Task<RegisterAccidentResponse> RegisterAsync(RegisterAccidentRequest request, CancellationToken ct)
    {
        return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            // The strategy may re-run this whole block after a transient failure: start from a clean slate.
            db.ChangeTracker.Clear();

            var policy = await db.Policies.AsNoTracking()
                .FirstOrDefaultAsync(p => p.PolicyNumber == request.PolicyNumber.Trim(), ct)
                ?? throw new DomainRuleException($"Policy {request.PolicyNumber} not found");

            var policyPlate = await db.Vehicles.AsNoTracking()
                .Where(v => v.Id == policy.VehicleId)
                .Select(v => v.PlateNo)
                .SingleAsync(ct);

            if (!request.Parties.Any(p => p.VehiclePlate is not null && NormalizePlate(p.VehiclePlate) == policyPlate))
                throw new DomainRuleException(
                    $"The policy's vehicle {policyPlate} must be involved in the accident (no party references it).");

            var duplicateRole = request.Parties
                .GroupBy(p => (Phone: p.Phone.Trim(), p.Role))
                .FirstOrDefault(g => g.Count() > 1);
            if (duplicateRole is not null)
                throw new DomainRuleException(
                    $"Party {duplicateRole.Key.Phone} is listed more than once as {duplicateRole.Key.Role}.");

            var reportedAt = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), India);
            if (request.AccidentAt > reportedAt)
                throw new DomainRuleException("An accident cannot be reported before it happened.");

            await using var tx = await db.Database.BeginTransactionAsync(ct);

            // Parties, natural key: phone.
            var phones = request.Parties.Select(p => p.Phone.Trim())
                .Concat(request.Vehicles.Select(v => v.OwnerPhone.Trim()))
                .Distinct()
                .ToList();
            var parties = await db.Parties.Where(p => phones.Contains(p.Phone)).ToDictionaryAsync(p => p.Phone, ct);
            foreach (var p in request.Parties.DistinctBy(p => p.Phone.Trim()))
            {
                if (parties.ContainsKey(p.Phone.Trim()))
                    continue;
                var party = Party.Create(p.FullName, p.Phone, p.City, p.DrivingLicenceNo, p.DrivingLicenceValidUntil);
                db.Parties.Add(party);
                parties[party.Phone] = party;
            }
            await db.SaveChangesAsync(ct);

            // Vehicles, natural key: plate. The owner is the party with OwnerPhone.
            var plates = request.Vehicles.Select(v => NormalizePlate(v.PlateNo))
                .Concat(request.Parties.Where(p => p.VehiclePlate is not null).Select(p => NormalizePlate(p.VehiclePlate!)))
                .Distinct()
                .ToList();
            var vehicles = await db.Vehicles.Where(v => plates.Contains(v.PlateNo)).ToDictionaryAsync(v => v.PlateNo, ct);
            foreach (var v in request.Vehicles.DistinctBy(v => NormalizePlate(v.PlateNo)))
            {
                if (vehicles.ContainsKey(NormalizePlate(v.PlateNo)))
                    continue;
                if (!parties.TryGetValue(v.OwnerPhone.Trim(), out var owner))
                    throw new DomainRuleException(
                        $"Owner {v.OwnerPhone} of vehicle {v.PlateNo} is not among the parties and not known.");
                var vehicle = Vehicle.Create(v.PlateNo, v.Make, v.Model, v.ManufacturingYear, v.VehicleType, owner.Id);
                db.Vehicles.Add(vehicle);
                vehicles[vehicle.PlateNo] = vehicle;
            }
            await db.SaveChangesAsync(ct);

            var number = await numbers.NextAsync("AR", ct);

            var accident = Accident.Create(number, request.AccidentAt, reportedAt, request.City, request.State,
                request.Area, request.Description, request.PoliceReportSummary);
            foreach (var p in request.Parties)
            {
                int? vehicleId = null;
                if (p.VehiclePlate is not null)
                    vehicleId = (vehicles.GetValueOrDefault(NormalizePlate(p.VehiclePlate))
                        ?? throw new DomainRuleException($"Vehicle {p.VehiclePlate} is not known.")).Id;
                accident.AddParty(parties[p.Phone.Trim()].Id, p.Role, vehicleId, p.InjuryNotes, p.Statement);
            }
            db.Accidents.Add(accident);
            await db.SaveChangesAsync(ct);

            await tx.CommitAsync(ct);
            return new RegisterAccidentResponse(number, reportedAt);
        });
    }

    /// <summary>Four flat queries keyed by accident id (no per-row queries).</summary>
    public async Task<ReportResponse?> GetReportAsync(string accidentNumber, CancellationToken ct)
    {
        var accident = await db.Accidents.AsNoTracking()
            .Where(a => a.AccidentNumber == accidentNumber)
            .Select(a => new { a.Id, a.AccidentNumber, a.AccidentAt, a.ReportedAt, a.City, a.State, a.Area, a.Description, a.PoliceReportSummary })
            .FirstOrDefaultAsync(ct);
        if (accident is null)
            return null;

        var involvements = db.AccidentParties.AsNoTracking().Where(ap => ap.AccidentId == accident.Id);

        var parties = await (
            from ap in involvements
            join p in db.Parties on ap.PartyId equals p.Id
            join v in db.Vehicles on ap.VehicleId equals v.Id into vs
            from v in vs.DefaultIfEmpty()
            orderby p.FullName, ap.Role
            select new ReportParty(p.FullName, p.Phone, ap.Role, v.PlateNo, ap.InjuryNotes, ap.Statement))
            .ToListAsync(ct);

        var vehicles = await db.Vehicles.AsNoTracking()
            .Where(v => involvements.Any(ap => ap.VehicleId == v.Id))
            .OrderBy(v => v.PlateNo)
            .Select(v => new ReportVehicle(v.PlateNo, v.Make, v.Model, v.ManufacturingYear, v.VehicleType))
            .ToListAsync(ct);

        var claims = await db.Claims.AsNoTracking()
            .Where(c => c.AccidentId == accident.Id)
            .OrderBy(c => c.ClaimNumber)
            .Select(c => new ReportClaim(c.ClaimNumber, c.Status, c.ClaimedAmount, c.ApprovedAmount))
            .ToListAsync(ct);

        return new ReportResponse(accident.AccidentNumber, accident.AccidentAt, accident.ReportedAt, accident.City,
            accident.State, accident.Area, accident.Description, accident.PoliceReportSummary, parties, vehicles, claims);
    }

    private static string NormalizePlate(string plate) => plate.Trim().ToUpperInvariant();
}
