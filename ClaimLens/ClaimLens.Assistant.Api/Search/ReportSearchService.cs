using System.Linq.Expressions;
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
        private const int Top = 5;

        public async Task<IReadOnlyList<ReportSearchHit>> SearchAsync(
            string query, string? city, DateOnly? from, DateOnly? to, CancellationToken ct)
        {
            var normalized = query.Normalize(NormalizationForm.FormC);
            var embedding = await embeddingGenerator.GenerateAsync(normalized, cancellationToken: ct);

            var keywords = normalized
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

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
            Expression<Func<ReportChunk, bool>> filter = city is null
                ? c => c.AccidentDate >= start && c.AccidentDate < end
                : c => c.City == city && c.AccidentDate >= start && c.AccidentDate < end;

            var options = new HybridSearchOptions<ReportChunk> { Filter = filter };

            var hits = new List<ReportSearchHit>();
            await foreach (var result in hybrid.HybridSearchAsync(embedding.Vector, keywords, Top, options, ct))
            {
                var r = result.Record;
                hits.Add(new ReportSearchHit(
                    r.ReportId, r.Section, r.City, r.AccidentDate.ToString("yyyy-MM-dd"), r.Content));
            }

            return hits;
        }
    }

    public record ReportSearchHit(string ReportId, string Section, string City, string AccidentDate, string Content);
}
