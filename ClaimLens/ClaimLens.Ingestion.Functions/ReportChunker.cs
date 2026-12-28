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

        // Azure AI Search keys allow only letters, digits, _, - and =.
        return Headings
            .Select(h => new TextChunk($"{reportId}_{Slug(h)}", reportId, h, city, date, sections[h]))
            .ToList();
    }

    private static string Slug(string heading) => heading.ToLowerInvariant().Replace(' ', '-');

    private static Dictionary<string, string> Split(string text)
    {
        var sections = new Dictionary<string, string>();
        string? heading = null;
        var body = new StringBuilder();

        void Flush()
        {
            if (heading is not null && body.ToString().Trim() is { Length: > 0 } content)
                sections[heading] = content;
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

    [GeneratedRegex(@"^Location:\s*(.+)$", RegexOptions.Multiline)]
    private static partial Regex LocationRegex();

    [GeneratedRegex(@"^Accident date:\s*(.+?)\s*IST\s*$", RegexOptions.Multiline)]
    private static partial Regex DateRegex();
}
