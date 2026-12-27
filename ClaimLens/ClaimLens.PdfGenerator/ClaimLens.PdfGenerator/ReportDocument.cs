using System.Globalization;
using ClaimLens.Domain.Enums;
using ClaimLens.SeedData;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ClaimLens.PdfGenerator;

// Left out on purpose:
// - Scenario: it is the answer label for evals, so it must never reach the search index.
// - Claim status and approved amount: they change; the agent gets them live from get_claim_status / get_report.
// - Phone and licence numbers: personal data the assistant does not need.
public sealed class ReportDocument(SeedReport report) : IDocument
{
    private static readonly CultureInfo India = CultureInfo.GetCultureInfo("en-IN");

    // Fixed dates, so the file does not record when it was generated.
    public DocumentMetadata GetMetadata() => new()
    {
        Title = $"Accident report {report.AccidentNumber}",
        Author = "ClaimLens (synthetic data)",
        CreationDate = report.ReportedAt,
        ModifiedDate = report.ReportedAt,
    };

    public void Compose(IDocumentContainer container) => container.Page(page =>
    {
        page.Size(PageSizes.A4);
        page.Margin(2, Unit.Centimetre);
        // Lato has no Devanagari letters; Nirmala UI (part of Windows) covers the Hindi statements.
        page.DefaultTextStyle(style => style.FontSize(11).FontFamily("Lato", "Nirmala UI"));

        page.Content().Column(column =>
        {
            column.Spacing(14);
            column.Item().Text($"Accident Report {report.AccidentNumber}").FontSize(18).Bold();

            // The ingestion step splits on these headings: keep them identical in every report.
            Section(column, "Accident Summary", AccidentSummary());
            Section(column, "Vehicles", report.Vehicles.Select(DescribeVehicle));
            Section(column, "Parties and Statements", report.Involvements.Select(DescribeInvolvement));
            Section(column, "Police Report", [report.PoliceReportSummary ?? "No police report was filed."]);
            Section(column, "Policy", [DescribePolicy(report.Policy)]);
            Section(column, "Claims", report.Claims.Count == 0
                ? ["No claim was filed for this accident."]
                : report.Claims.Select(DescribeClaim));
        });

        page.Footer().AlignCenter().Text("Synthetic data. Not a real accident report.").FontSize(8);
    });

    private static void Section(ColumnDescriptor column, string heading, IEnumerable<string> paragraphs)
    {
        column.Item().Column(section =>
        {
            section.Spacing(5);
            section.Item().Text(heading).FontSize(13).Bold();
            foreach (var paragraph in paragraphs)
                section.Item().Text(paragraph);
        });
    }

    private IEnumerable<string> AccidentSummary() =>
    [
        $"Accident date: {FormatTime(report.AccidentAt)}",
        $"Reported: {FormatTime(report.ReportedAt)}",
        $"Location: {report.Area}, {report.City}, {report.State}",
        report.Description,
    ];

    private static string DescribeVehicle(SeedVehicle v) =>
        $"{v.PlateNo}: {v.Make} {v.Model}, {v.ManufacturingYear}, {v.VehicleType}";

    private string DescribeInvolvement(SeedInvolvement involvement)
    {
        var party = report.Parties.Single(p => p.Phone == involvement.PartyPhone);

        var text = $"{party.FullName} ({involvement.Role}";
        if (involvement.VehiclePlate is not null)
            text += $", vehicle {involvement.VehiclePlate}";
        text += ").";

        if (involvement.Role == PartyRole.Driver && party.DrivingLicenceValidUntil is { } validUntil)
            text += $" Driving licence valid until {FormatDate(validUntil)}.";
        if (involvement.InjuryNotes is not null)
            text += $" Injury: {involvement.InjuryNotes}";
        if (involvement.Statement is not null)
            text += $" Statement: {involvement.Statement}";

        return text;
    }

    private static string DescribePolicy(SeedPolicy p) =>
        $"Policy {p.PolicyNumber}, {p.CoverType} cover for vehicle {p.VehiclePlate}, " +
        $"valid from {FormatDate(p.StartDate)} to {FormatDate(p.EndDate)}.";

    private static string DescribeClaim(SeedClaim c)
    {
        var text = $"Claim {c.ClaimNumber}, filed {FormatTime(c.FiledAt)}. " +
                   $"Claimed amount: INR {c.ClaimedAmount.ToString("N0", India)}. Damage: {c.DamageNotes}";

        if (c.SurveyorNotes is not null)
            text += $" Surveyor notes: {c.SurveyorNotes}";
        if (c.PreviousClaimNumber is not null)
            text += $" Re-filed after claim {c.PreviousClaimNumber}.";

        return text;
    }

    private static string FormatTime(DateTimeOffset value) =>
        value.ToString("d MMMM yyyy, HH:mm", CultureInfo.InvariantCulture) + " IST";

    private static string FormatDate(DateOnly value) =>
        value.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
}