using System.Globalization;
using System.Linq.Expressions;
using System.Text.RegularExpressions;
using System.Text;
using ClaimLens.Search;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;

namespace ClaimLens.Assistant.Api.Search
{
    public class ReportSearchService(
        IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator,
        VectorStoreCollection<string, ReportChunk> collection)
    {
        private static readonly TimeSpan IstOffset = TimeSpan.FromMinutes(330);

        // Top counts chunks, not reports, so over-fetch chunks, then group by report:
        // best 2 chunks per report, first MaxReports reports (ranked by their best chunk).
        private const int ChunksToFetch = 30;
        private const int MaxReports = 5;

        /// <summary>The cities present in the index; use this list in the tool description.</summary>
        public const string CityNames =
            "Ahmedabad, Bengaluru, Chennai, Delhi, Hyderabad, Indore, Jaipur, Kochi, Kolkata, Lucknow, Mumbai, Pune";

        public static readonly IReadOnlyList<string> Cities =
            CityNames.Split(", ", StringSplitOptions.RemoveEmptyEntries);

        private static readonly Dictionary<string, string> CityLookup = BuildCityLookup();

        private static Dictionary<string, string> BuildCityLookup()
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in Cities) map[c] = c;
            map["Bangalore"] = "Bengaluru";
            map["New Delhi"] = "Delhi";
            map["Bombay"] = "Mumbai";
            map["Madras"] = "Chennai";
            map["Calcutta"] = "Kolkata";
            map["Cochin"] = "Kochi";
            return map;
        }

        private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "a", "an", "the", "and", "or", "of", "in", "on", "at", "to", "for", "with", "by", "from",
            "is", "are", "was", "were", "be", "been", "it", "this", "that", "these", "those",
            "me", "my", "show", "give", "find", "list", "get", "tell", "about", "any", "all",
            "report", "reports", "claim", "claims", "what", "which", "who", "when", "where", "how",
            "fir", "no", "number","accident", "accidents", "because", "due"
        };

        public async Task<IReadOnlyList<ReportSearchHit>> SearchAsync(
            string query, string? city, DateOnly? from, DateOnly? to, CancellationToken ct)
        {
            var normalized = query.Normalize(NormalizationForm.FormC);
            var embedding = await embeddingGenerator.GenerateAsync(normalized, cancellationToken: ct);

            var keywords = BuildKeywords(query);
            var canonicalCity = ResolveCity(city);

            var hybrid = collection as IKeywordHybridSearchable<ReportChunk>
                ?? throw new InvalidOperationException(
                    "The vector store collection does not support keyword hybrid search.");

            // IST start of `from` (inclusive); IST start of the day after `to` (exclusive).
            var start = from is { } f
                ? new DateTimeOffset(f.ToDateTime(TimeOnly.MinValue), IstOffset)
                : DateTimeOffset.MinValue;
            var end = to is { } t
                ? new DateTimeOffset(t.AddDays(1).ToDateTime(TimeOnly.MinValue), IstOffset)
                : DateTimeOffset.MaxValue;

            // Two explicit lambdas: `city == null || ...` may not translate to an Azure filter.
            Expression<Func<ReportChunk, bool>> filter = canonicalCity is null
                ? c => c.AccidentDate >= start && c.AccidentDate < end
                : c => c.City == canonicalCity && c.AccidentDate >= start && c.AccidentDate < end;

            var options = new HybridSearchOptions<ReportChunk> { Filter = filter };

            var chunks = new List<ReportChunk>();
            await foreach (var result in hybrid.HybridSearchAsync(embedding.Vector, keywords, ChunksToFetch, options, ct))
            {
                chunks.Add(result.Record);
            }

            // Results are ranked best-first and GroupBy keeps first-occurrence order, so groups come out
            // ordered by their best chunk and each group's chunks stay in rank order.
            return chunks
                .GroupBy(r => r.ReportId)
                .Take(MaxReports)
                .SelectMany(g => g.Take(2))
                .Select(r => new ReportSearchHit(
                    r.ReportId, r.Section, r.City,
                    r.AccidentDate.ToOffset(IstOffset).ToString("yyyy-MM-dd"), r.Content))
                .ToList();
        }

        // "number/year" as in FIR 1932/2026: the part before the slash is the identifier, whatever its size,
        // and the part after it is the year.
        private static readonly Regex NumberSlashYear = new(@"(?<![\d/])(\d+)\s*/\s*\d{4}(?!\d)", RegexOptions.Compiled);

        // Keyword rule: a keyword helps only if it is rare. 2892 pins one report, while a year like 2026
        // is in nearly every chunk. So, before splitting the text:
        //   1. number/year patterns are cut out; the number is kept as a protected keyword (the year rule
        //      below never touches it) and the year after the slash is dropped;
        //   2. the rest is split on non-letter/digit characters (Unicode-aware, so Hindi survives), and
        //      stop words and 1-character tokens are dropped;
        //   3. standalone year-like tokens (4 digits, 1900-2100, e.g. "August 2026") are dropped whenever
        //      anything else is left; "FIR 2026" alone still searches for 2026.
        public static List<string> BuildKeywords(string query)
        {
            var text = query.Normalize(NormalizationForm.FormC);

            var protectedIds = NumberSlashYear.Matches(text).Select(m => m.Groups[1].Value).ToList();
            text = NumberSlashYear.Replace(text, " ");

            foreach (Match m in VehiclePlate.Matches(text))
            {
                protectedIds.Add(m.Groups[1].Value);
                protectedIds.Add(m.Groups[2].Value);
            }
            text = VehiclePlate.Replace(text, " ");

            var words = new List<string>();
            var sb = new StringBuilder();
            foreach (var ch in text)
            {
                if (char.IsLetterOrDigit(ch) || char.GetUnicodeCategory(ch) is
                    UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark)
                {
                    sb.Append(ch);
                }
                else if (sb.Length > 0)
                {
                    words.Add(sb.ToString());
                    sb.Clear();
                }
            }
            if (sb.Length > 0) words.Add(sb.ToString());

            var distinct = words.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var meaningful = distinct.Where(w => w.Length > 1 && !StopWords.Contains(w)).ToList();
            var withoutYears = meaningful.Where(w => !IsYear(w)).ToList();

            var rest = withoutYears.Count > 0 || protectedIds.Count > 0
                ? withoutYears
                : meaningful.Count > 0 ? meaningful : distinct;
        
            return protectedIds.Concat(rest).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static readonly Regex VehiclePlate = new(
            @"(?<![A-Za-z0-9])[A-Za-z]{2}[\s-]*\d{1,2}[\s-]*([A-Za-z]{1,2})[\s-]*(\d{4})(?!\d)",
            RegexOptions.Compiled);

        private static bool IsYear(string w) =>
            w.Length == 4 && int.TryParse(w, NumberStyles.None, CultureInfo.InvariantCulture, out var y)
            && y is >= 1900 and <= 2100;

        // Blank city = no filter. Known names/aliases map to the index spelling, case-insensitively.
        // Unknown names pass through trimmed (exact match, likely no results).
        private static string? ResolveCity(string? city)
        {
            if (string.IsNullOrWhiteSpace(city)) return null;
            var trimmed = city.Trim();
            return CityLookup.TryGetValue(trimmed, out var canonical) ? canonical : trimmed;
        }
    }

    public record ReportSearchHit(string ReportId, string Section, string City, string AccidentDate, string Content);
}
