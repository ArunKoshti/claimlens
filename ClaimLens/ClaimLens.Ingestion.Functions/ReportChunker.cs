using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ClaimLens.Ingestion.Functions;

public sealed partial class ReportChunker
{
    private static readonly string[] Headings =
        ["Accident Summary", "Vehicles", "Parties and Statements", "Police Report", "Policy", "Claims"];

    private const string Footer = "Synthetic data. Not a real accident report.";
    private static readonly TimeSpan Ist = TimeSpan.FromHours(5.5);

    public IReadOnlyList<TextChunk> Chunk(string reportId, string text)
    {
        var sections = Split(text);

        // A missing section must fail loudly (poison message) rather than index a partial report.
        var missing = Headings.Where(h => !sections.ContainsKey(h)).ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException($"Report {reportId} is missing sections: {string.Join(", ", missing)}.");

        var summary = sections["Accident Summary"];

        var city = ParseCity(summary) ?? throw new InvalidOperationException($"Report {reportId}: no location found.");
        var date = ParseDate(summary) ?? throw new InvalidOperationException($"Report {reportId}: no accident date found.");

        sections["Parties and Statements"] = AddVehicleDetails(sections["Parties and Statements"], sections["Vehicles"]);

        // Azure AI Search keys allow only letters, digits, _, - and =.
        return Headings
            .Select(h => new TextChunk($"{reportId}_{Slug(h)}", reportId, h, city, date,
                WithContext(reportId, h, city, date, sections[h])))
            .ToList();
    }

    // A section body alone is ambiguous ("No police report was filed." - for which accident?),
    // so every chunk opens with a line identifying the report it belongs to.
    private static string WithContext(string reportId, string section, string city, DateTimeOffset date, string body) =>
        $"Report {reportId} | {section} | {city}, {date.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)}\n{Unwrap(body)}";

    // Join lines with spaces so the PDF's line wrapping doesn't leak into the embedded text.
    private static string Unwrap(string body) => WhitespaceRegex().Replace(body, " ").Trim();

    private static string Slug(string heading) => heading.ToLowerInvariant().Replace(' ', '-');

    private static Dictionary<string, string> Split(string text)
    {
        var sections = new Dictionary<string, string>();
        string? heading = null;
        var body = new StringBuilder();

        void Flush()
        {
            if (heading is not null && body.ToString().Trim() is { Length: > 0 } content)
            {
                // A wrapped body line that happens to equal a heading must not silently replace the real section.
                if (!sections.TryAdd(heading, content))
                    throw new InvalidOperationException($"Duplicate section heading \"{heading}\".");
            }
            body.Clear();
        }

        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line == Footer)
                continue;

            if (Array.IndexOf(Headings, line) >= 0)
            {
                Flush();
                heading = line;
            }
            else if (heading is not null)
            {
                body.AppendLine(line);
            }
        }
        Flush();

        return sections;
    }

    private static string? ParseCity(string summary)
    {
        var match = LocationRegex().Match(summary);
        if (!match.Success) return null;

        // "Area, City, State": the area itself may contain commas, so count from the end.
        var parts = match.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries);
        return parts.Length >= 2 ? parts[^2] : null;
    }

    private static DateTimeOffset? ParseDate(string summary)
    {
        var match = DateRegex().Match(summary);
        if (!match.Success) return null;

        return DateTime.TryParseExact(match.Groups[1].Value, "d MMMM yyyy, HH:mm",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var local)
            ? new DateTimeOffset(local, Ist)
            : null;
    }

    private static string AddVehicleDetails(string parties, string vehicles)
    {
        parties = Unwrap(parties);   // a plate could be split across two PDF lines
        foreach (Match m in VehicleRegex().Matches(Unwrap(vehicles)))
        {
            var plate = Regex.Escape(m.Groups[1].Value);
            parties = Regex.Replace(parties, $@"\bvehicle {plate}\b",
                _ => $"vehicle {m.Groups[1].Value} [{m.Groups[2].Value}, {m.Groups[3].Value}]");
        }
        return parties;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"^Location:\s*(.+)$", RegexOptions.Multiline)]
    private static partial Regex LocationRegex();

    [GeneratedRegex(@"^Accident date:\s*(.+?)\s*IST\s*$", RegexOptions.Multiline)]
    private static partial Regex DateRegex();

    // Groups: 1 = plate, 2 = make and model, 3 = type
    [GeneratedRegex(@"([A-Z]{2} \d{1,2} [A-Z]{1,3} \d{4}): (.+?), \d{4}, (\w+)")]
    private static partial Regex VehicleRegex();
}
