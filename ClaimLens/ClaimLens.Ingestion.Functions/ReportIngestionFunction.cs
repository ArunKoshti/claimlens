using ClaimLens.Search;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.VectorData;

namespace ClaimLens.Ingestion.Functions;

public sealed class ReportIngestionFunction(
    PdfTextExtractor extractor,
    ReportChunker chunker,
    ILogger<ReportIngestionFunction> logger,
    IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator,
    VectorStoreCollection<string, ReportChunk> collection)
{
    [Function(nameof(ReportIngestionFunction))]
    public async Task Run([BlobTrigger("reports/{name}.pdf", Connection = "AzureWebJobsStorage")] Stream pdf, string name,
        CancellationToken ctToken)
    {
        logger.LogInformation("Triggered for {ReportId}", name);

        var text = extractor.Extract(pdf);
        var chunks = chunker.Chunk(name, text);

        logger.LogInformation("Report {ReportId}: extracted {Length} characters, {ChunkCount} chunks",
            name, text.Length, chunks.Count);

        foreach (var chunk in chunks)
        {
            logger.LogInformation("Chunk {ChunkId} section {Section}, {Length} characters",
                chunk.Id, chunk.Section, chunk.Content.Length);
        }

        var embeddings = await embeddingGenerator.GenerateAsync(
            chunks.Select(c => c.Content), cancellationToken: ctToken);

        if (embeddings.Count != chunks.Count)
        {
            throw new InvalidOperationException(
                $"Report {name}: expected {chunks.Count} embeddings but received {embeddings.Count}.");
        }

        logger.LogInformation("Report {ReportId}: generated {EmbeddingCount} embeddings, vector length {VectorLength}",
            name, embeddings.Count, embeddings.Count > 0 ? embeddings[0].Vector.Length : 0);

        var records = chunks.Select((chunk, i) => new ReportChunk
        {
            Id = chunk.Id,
            ReportId = chunk.ReportId,
            Section = chunk.Section,
            City = chunk.City,
            AccidentDate = chunk.AccidentDate,
            Content = chunk.Content,
            ContentVector = embeddings[i].Vector
        }).ToList();

        await collection.UpsertAsync(records, ctToken);

        logger.LogInformation("Report {ReportId}: upserted {RecordCount} records", name, records.Count);
    }
}
