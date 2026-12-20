using Bogus;
using ClaimLens.Domain.Enums;
using ClaimLens.SeedData;

namespace ClaimLens.DataGenerator;

/// <summary>How a report's claim ends up. Picked first, so the rest of the report can be shaped to match.</summary>
internal enum Outcome { NoClaim, Registered, UnderReview, Approved, Settled, Rejected, RejectedClosed, Cancelled, Refiled }

internal enum RejectionReason { LicenceExpired, DrunkDriving, ThirdPartyOnlyCover, PreExistingDamage, LateIntimation, MissingDocuments }

/// <summary>
/// Builds one report at a time. Each report gets its OWN seed (1000 + index), so changing how
/// report 57 is built does not shift the random sequence of reports 58..200.
/// </summary>
internal sealed class ReportGenerator(DateTimeOffset referenceNow, int filingWindowDays)
{
    public static readonly TimeSpan Ist = TimeSpan.FromHours(5.5);
    private static readonly DateTimeOffset EarliestAccident = new(2026, 6, 1, 0, 0, 0, Ist);

    // Deliberate patterns for later RAG / fraud questions.
    private const int RepeatClaimantEvery = 40;      // reports 40, 80, ... reuse the policy holder of report (n - 17)
    private const int RepeatClaimantLookBack = 17;
    private const int WitnessSourceReport = 11;      // this report's witness turns up again in...
    private static readonly int[] RepeatWitnessReports = [33, 66, 99, 133, 166, 199];

    private static readonly Outcome[] Outcomes = Enum.GetValues<Outcome>();
    private static readonly float[] OutcomeWeights = [12, 12, 15, 12, 22, 6, 10, 6, 5];
    // Minimum age (days before referenceNow) so the claim has time to reach that status.
    private static readonly int[] OutcomeMinAgeDays = [1, 1, 8, 22, 35, 22, 40, 12, 30];

    private static readonly RejectionReason[] DecisionRejections =
        [RejectionReason.LicenceExpired, RejectionReason.DrunkDriving, RejectionReason.ThirdPartyOnlyCover,
         RejectionReason.PreExistingDamage, RejectionReason.LateIntimation];
    private static readonly float[] DecisionRejectionWeights = [3, 2, 3, 3, 2];

    private static readonly int[] Hours = Enumerable.Range(0, 24).ToArray();
    private static readonly float[] HourWeights =
        [1, 1, 1, 1, 1, 2, 3, 5, 8, 9, 7, 5, 5, 5, 5, 6, 7, 9, 10, 10, 8, 6, 4, 2];

    private static readonly VehicleType[] VehicleTypes = [VehicleType.Car, VehicleType.TwoWheeler, VehicleType.Commercial];
    private static readonly Language[] Languages = [Language.English, Language.Hinglish, Language.Hindi];

    private readonly List<SeedReport> _generated = [];

    public SeedReport Generate(int index)
    {
        var faker = new Faker("en_IND") { Random = new Randomizer(1000 + index) };
        var r = faker.Random;

        var outcome = Pick(r, Outcomes, OutcomeWeights);
        RejectionReason? rejection = outcome switch
        {
            Outcome.Rejected or Outcome.RejectedClosed => Pick(r, DecisionRejections, DecisionRejectionWeights),
            Outcome.Refiled => RejectionReason.MissingDocuments,
            _ => null,
        };
        var scenario = Pick(r, TextBank.Scenarios, TextBank.Scenarios.Select(s => s.Weight).ToArray());

        // ---- Reused parties (deterministic by index) ----
        SeedParty? reusedHolder = index % RepeatClaimantEvery == 0
            ? HolderOf(_generated[index - RepeatClaimantLookBack - 1])
            : null;
        SeedParty? reusedWitness = RepeatWitnessReports.Contains(index)
            ? WitnessOf(_generated[WitnessSourceReport - 1])
            : null;

        var city = reusedHolder is not null ? CityNamed(reusedHolder.City)
                 : reusedWitness is not null ? CityNamed(reusedWitness.City)
                 : Pick(r, ReferenceData.Cities, ReferenceData.Cities.Select(c => c.Weight).ToArray());
        var area = r.ArrayElement(city.Areas);

        // ---- When ----
        var maxAge = (int)(referenceNow - EarliestAccident).TotalDays;
        var ageDays = r.Int(OutcomeMinAgeDays[(int)outcome], maxAge);
        var accidentDay = DateOnly.FromDateTime(referenceNow.DateTime).AddDays(-ageDays);
        var accidentAt = new DateTimeOffset(
            accidentDay.ToDateTime(new TimeOnly(Pick(r, Hours, HourWeights), r.Int(0, 59))), Ist);

        var reportDelay = rejection == RejectionReason.LateIntimation
            ? TimeSpan.FromDays(r.Int(6, 12)) + TimeSpan.FromHours(r.Int(0, 8))
            : outcome == Outcome.Refiled ? TimeSpan.FromMinutes(r.Int(30, 360))
            : r.Double() switch
            {
                < 0.70 => TimeSpan.FromMinutes(r.Int(30, 360)),
                < 0.95 => TimeSpan.FromHours(r.Int(6, 72)),
                _ => TimeSpan.FromDays(r.Int(3, 5)),
            };
        var reportedAt = Min(accidentAt + reportDelay, referenceNow.AddMinutes(-5));

        Language Lang() => Pick(r, Languages, [0.5f, 0.3f, 0.2f]);
        string Injury() => r.ArrayElement(TextBank.InjuryNotes).Replace("{hospital}", r.ArrayElement(ReferenceData.Hospitals));

        SeedParty NewParty(int slot, bool withLicence, CityInfo home) => new(
            faker.Name.FullName(),
            Phone(index, slot),
            home.Name,
            withLicence ? $"{home.StateCode}{r.ArrayElement(home.RtoCodes):D2} {r.Int(2005, 2022)}{index:D4}{slot:D3}" : null,
            withLicence ? new DateOnly(r.Int(2027, 2040), r.Int(1, 12), r.Int(1, 28)) : null);

        var parties = new List<SeedParty>();
        var vehicles = new List<SeedVehicle>();
        var involvements = new List<SeedInvolvement>();

        // ---- Insured side ----
        var holder = reusedHolder ?? NewParty(0, withLicence: true, city);
        var insuredType = Pick(r, VehicleTypes, [0.5f, 0.4f, 0.1f]);
        var insuredModel = PickModel(r, insuredType);
        var insuredVehicle = new SeedVehicle(
            Plate(r, city, index * 10), insuredModel.Make, insuredModel.Model,
            r.Int(2012, accidentDay.Year), insuredType, holder.Phone);
        parties.Add(holder);
        vehicles.Add(insuredVehicle);

        // A reused holder must stay byte-for-byte identical, so an expired licence goes on another driver.
        var someoneElseDrives = r.Bool(0.15f) || (rejection == RejectionReason.LicenceExpired && reusedHolder is not null);
        var driver = someoneElseDrives ? NewParty(1, withLicence: true, city) : holder;
        if (rejection == RejectionReason.LicenceExpired)
            driver = driver with { DrivingLicenceValidUntil = accidentDay.AddDays(-r.Int(10, 400)) };
        if (someoneElseDrives)
            parties.Add(driver);
        else
            parties[0] = holder = driver;   // holder drives: keep one record

        involvements.Add(new(driver.Phone, PartyRole.Driver, insuredVehicle.PlateNo,
            r.Bool(0.12f) ? Injury() : null, scenario.InsuredStatement.In(Lang())));
        if (someoneElseDrives)
            involvements.Add(new(holder.Phone, PartyRole.Owner, insuredVehicle.PlateNo, null, null));

        // ---- Other side ----
        var other = "vehicle";
        if (scenario.HasThirdPartyVehicle)
        {
            var tpType = scenario.ThirdPartyVehicleType ?? Pick(r, VehicleTypes, [0.55f, 0.25f, 0.2f]);
            var tpModel = PickModel(r, tpType);
            var tp = NewParty(2, withLicence: true, city);
            var tpVehicle = new SeedVehicle(
                Plate(r, city, index * 10 + 2), tpModel.Make, tpModel.Model, r.Int(2010, accidentDay.Year), tpType, tp.Phone);
            other = $"{tpModel.Make} {tpModel.Model}";
            parties.Add(tp);
            vehicles.Add(tpVehicle);
            involvements.Add(new(tp.Phone, PartyRole.ThirdParty, tpVehicle.PlateNo, null, scenario.ThirdPartyStatement!.In(Lang())));
            if (scenario.ThirdPartyInjured)
                involvements.Add(new(tp.Phone, PartyRole.Injured, null, Injury(), null));
        }

        if (scenario.HasPedestrian)
        {
            var pedestrian = NewParty(3, withLicence: false, city);
            parties.Add(pedestrian);
            involvements.Add(new(pedestrian.Phone, PartyRole.Injured, null, Injury(), scenario.ThirdPartyStatement!.In(Lang())));
        }

        if (reusedWitness is not null || index == WitnessSourceReport || r.Bool(0.45f))
        {
            var witness = reusedWitness ?? NewParty(4, withLicence: false, city);
            parties.Add(witness);
            involvements.Add(new(witness.Phone, PartyRole.Witness, null, null, scenario.WitnessStatement.In(Lang())));
        }

        // ---- Narrative ----
        var description = r.ArrayElement(scenario.Descriptions)
            .Replace("{area}", area).Replace("{city}", city.Name)
            .Replace("{insured}", $"{insuredModel.Make} {insuredModel.Model}").Replace("{other}", other);
        var policeSummary = PoliceSummary(r, scenario.Scenario, area);
        if (rejection == RejectionReason.DrunkDriving)
            policeSummary = (policeSummary ?? $"Traffic police attended the spot at {area}.")
                + $" Breath analyser test of the insured driver was positive ({r.Int(45, 120)} mg/100 ml).";

        // ---- Policy ----
        var cover = rejection == RejectionReason.ThirdPartyOnlyCover || (outcome == Outcome.NoClaim && r.Bool(0.2f))
            ? CoverType.ThirdParty
            : CoverType.Comprehensive;
        var policyStart = accidentDay.AddDays(-r.Int(5, 360));
        var policy = new SeedPolicy(
            $"CLP-{policyStart.Year}-{index:D4}{r.Int(10, 99)}", holder.Phone, insuredVehicle.PlateNo,
            cover, policyStart, policyStart.AddYears(1).AddDays(-1));

        // ---- Claims ----
        var claims = BuildClaims(r, index, outcome, rejection, scenario, insuredType, holder.Phone, accidentAt, reportedAt);

        var report = new SeedReport(
            $"TMP-{index:D3}", accidentAt, reportedAt, city.Name, city.State, area, scenario.Scenario.ToString(),
            description, policeSummary, parties, vehicles, involvements, policy, claims);

        _generated.Add(report);
        return report;
    }

    private List<SeedClaim> BuildClaims(
        Randomizer r, int index, Outcome outcome, RejectionReason? rejection, ScenarioText scenario,
        VehicleType insuredType, string claimantPhone, DateTimeOffset accidentAt, DateTimeOffset reportedAt)
    {
        if (outcome == Outcome.NoClaim)
            return [];

        var lastAllowedFiling = Min(accidentAt.AddDays(filingWindowDays), referenceNow);
        var refile = outcome == Outcome.Refiled;
        var filedAt = NextOfficeSlot(r, reportedAt.AddDays(r.Int(0, refile ? 1 : 7)));
        if (filedAt > lastAllowedFiling)
            return [];   // too recent to have been claimed yet

        var amount = ClaimedAmount(r, insuredType, scenario.SeverityFactor);
        var damage = r.ArrayElement(insuredType == VehicleType.TwoWheeler ? scenario.TwoWheelerDamage : scenario.CarDamage);
        var officer = r.ArrayElement(ReferenceData.Officers);

        ClaimStatus[] path = outcome switch
        {
            Outcome.Registered => [],
            Outcome.UnderReview => [ClaimStatus.UnderReview],
            Outcome.Approved => [ClaimStatus.UnderReview, ClaimStatus.Approved],
            Outcome.Settled => [ClaimStatus.UnderReview, ClaimStatus.Approved, ClaimStatus.Settled],
            Outcome.Rejected => [ClaimStatus.UnderReview, ClaimStatus.Rejected],
            Outcome.RejectedClosed or Outcome.Refiled => [ClaimStatus.UnderReview, ClaimStatus.Rejected, ClaimStatus.Closed],
            Outcome.Cancelled => r.Bool(0.5f) ? [ClaimStatus.Cancelled] : [ClaimStatus.UnderReview, ClaimStatus.Cancelled],
            _ => throw new ArgumentOutOfRangeException(nameof(outcome)),
        };

        var first = BuildClaim(r, $"TMP-{index:D3}-1", claimantPhone, amount, damage, filedAt, officer, path,
            rejection, previousClaimNumber: null, fast: refile);
        var claims = new List<SeedClaim> { first };

        // Re-filed after a documents rejection: a new claim for the same accident, linked to the old one.
        if (refile && first.StatusChanges[^1].To == ClaimStatus.Closed)
        {
            var refiledAt = NextOfficeSlot(r, first.StatusChanges[^1].At.AddDays(r.Int(1, 3)));
            if (refiledAt <= lastAllowedFiling)
            {
                ClaimStatus[] secondPath = r.Int(0, 3) switch
                {
                    0 => [],
                    1 => [ClaimStatus.UnderReview],
                    2 => [ClaimStatus.UnderReview, ClaimStatus.Approved],
                    _ => [ClaimStatus.UnderReview, ClaimStatus.Approved, ClaimStatus.Settled],
                };
                claims.Add(BuildClaim(r, $"TMP-{index:D3}-2", claimantPhone, amount,
                    damage + " Repair estimate and FIR copy now submitted.", refiledAt, officer, secondPath,
                    rejection: null, previousClaimNumber: first.ClaimNumber, fast: false));
            }
        }

        return claims;
    }

    private SeedClaim BuildClaim(
        Randomizer r, string tempNumber, string claimantPhone, decimal amount, string damage, DateTimeOffset filedAt,
        string officer, ClaimStatus[] path, RejectionReason? rejection, string? previousClaimNumber, bool fast)
    {
        var changes = new List<SeedStatusChange> { new(ClaimStatus.Registered, filedAt, "portal", null) };
        decimal? approved = null;
        string? surveyorNotes = null;

        foreach (var to in path)
        {
            var gapDays = to switch
            {
                ClaimStatus.UnderReview => fast ? 1 : r.Int(1, 5),
                ClaimStatus.Approved or ClaimStatus.Rejected => fast ? r.Int(2, 3) : r.Int(3, 15),
                ClaimStatus.Settled => r.Int(2, 10),
                ClaimStatus.Closed => fast ? 1 : r.Int(3, 15),
                _ => r.Int(1, 7),
            };
            var at = NextOfficeSlot(r, changes[^1].At.AddDays(gapDays));
            if (at > referenceNow)
                break;   // has not happened yet

            string? reason = to switch
            {
                ClaimStatus.Rejected => RejectionText(rejection!.Value),
                ClaimStatus.Cancelled => r.ArrayElement(TextBank.CancelReasons),
                _ => null,
            };
                changes.Add(new(to, at, to == ClaimStatus.Settled ? "accounts.system" : officer, reason));

            if (to == ClaimStatus.UnderReview)
                surveyorNotes = rejection == RejectionReason.PreExistingDamage
                    ? TextBank.PreExistingDamageSurveyorNote
                    : r.ArrayElement(TextBank.SurveyorNotes);
            if (to == ClaimStatus.Approved)
                approved = Math.Max(100, Math.Floor(amount * (decimal)r.Double(0.6, 1.0) / 100) * 100);
        }

        return new SeedClaim(tempNumber, claimantPhone, amount, damage, filedAt, approved, surveyorNotes,
            previousClaimNumber, changes);
    }

    // ---------- helpers ----------

    /// <summary>
    /// Bogus's WeightedRandom expects weights that add up to 1.0; with raw weights such as [12, 15, 22]
    /// it always returns the first item. Normalise here so callers can use readable relative weights.
    /// </summary>
    private static T Pick<T>(Randomizer r, T[] items, float[] weights)
    {
        var total = weights.Sum();
        return r.WeightedRandom(items, weights.Select(w => w / total).ToArray());
    }

    private static string Phone(int index, int slot) => $"+91 98{index:D3} 1{slot:D4}";   // unique by construction

    private static string Plate(Randomizer r, CityInfo city, int serial) =>
        $"{city.StateCode} {r.ArrayElement(city.RtoCodes):D2} " +
        $"{r.ArrayElement(ReferenceData.PlateLetters.ToCharArray())}{r.ArrayElement(ReferenceData.PlateLetters.ToCharArray())} " +
        $"{serial:D4}";                                                                  // unique: serial is unique

    private static VehicleModelInfo PickModel(Randomizer r, VehicleType type) =>
        r.ArrayElement(ReferenceData.Models.Where(m => m.Type == type).ToArray());

    private static CityInfo CityNamed(string name) => ReferenceData.Cities.Single(c => c.Name == name);

    private static SeedParty HolderOf(SeedReport report) =>
        report.Parties.Single(p => p.Phone == report.Policy.HolderPhone);

    private static SeedParty WitnessOf(SeedReport report)
    {
        var phone = report.Involvements.First(i => i.Role == PartyRole.Witness).PartyPhone;
        return report.Parties.Single(p => p.Phone == phone);
    }

    /// <summary>Office hours 10:00-18:00 IST: claims staff do not change statuses at 3 am.</summary>
    private static DateTimeOffset NextOfficeSlot(Randomizer r, DateTimeOffset after)
    {
        var day = after.Date;
        if (after.Hour >= 17) day = day.AddDays(1);
        if (after.Hour < 10 || after.Hour >= 17)
            return new DateTimeOffset(day.AddHours(10).AddMinutes(r.Int(0, 420)), Ist);
        return after.AddMinutes(r.Int(10, 120));
    }

    /// <summary>Log-normal: most claims are small, a few are large. About 4% are near total loss.</summary>
    private static decimal ClaimedAmount(Randomizer r, VehicleType type, float severity)
    {
        var median = type switch { VehicleType.TwoWheeler => 12_000d, VehicleType.Commercial => 90_000d, _ => 60_000d };
        var normal = Math.Sqrt(-2 * Math.Log(1 - r.Double())) * Math.Cos(2 * Math.PI * r.Double());
        var amount = median * severity * Math.Exp(0.6 * normal);
        if (r.Bool(0.04f)) amount *= 4;
        amount = Math.Clamp(amount, 2_500, 1_500_000);
        return (decimal)(Math.Round(amount / 500) * 500);
    }

    private static string? PoliceSummary(Randomizer r, Scenario scenario, string area)
    {
        var fir = r.Int(100, 2999);
        return scenario switch
        {
            Scenario.ParkedHitAndRun =>
                $"FIR No. {fir}/2026 registered at {area} police station against an unknown vehicle.",
            Scenario.Pedestrian or Scenario.TwoWheelerCutIn =>
                $"FIR No. {fir}/2026 registered at {area} police station under BNS Sections 281 and 125(a); medical report of the injured person attached.",
            _ => r.Double() switch
            {
                < 0.25 => $"FIR No. {fir}/2026 registered at {area} police station under BNS Section 281 (rash driving).",
                < 0.50 => $"Complaint recorded at {area} police station; no FIR as the parties agreed on the spot.",
                _ => null,
            },
        };
    }

    private static string RejectionText(RejectionReason reason) => reason switch
    {
        RejectionReason.LicenceExpired => "Driver's licence had expired on the accident date.",
        RejectionReason.DrunkDriving => "Police report records that the insured driver was under the influence of alcohol.",
        RejectionReason.ThirdPartyOnlyCover => "Policy is third-party only; own damage is not covered.",
        RejectionReason.PreExistingDamage => "Surveyor found that the damage is older than the reported accident.",
        RejectionReason.LateIntimation => "Accident was reported to the insurer too late for a spot survey.",
        RejectionReason.MissingDocuments => "Repair estimate and FIR copy were not submitted within 7 days of the request.",
        _ => throw new ArgumentOutOfRangeException(nameof(reason)),
    };

    private static DateTimeOffset Min(DateTimeOffset a, DateTimeOffset b) => a < b ? a : b;
}
