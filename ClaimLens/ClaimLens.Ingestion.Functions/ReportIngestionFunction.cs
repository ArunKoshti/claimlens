using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace ClaimLens.Ingestion.Functions;

public sealed class ReportIngestionFunction(
    PdfTextExtractor extractor,
    ReportChunker chunker,
    ILogger<ReportIngestionFunction> logger)
{
    [Function(nameof(ReportIngestionFunction))]
    public void Run([BlobTrigger("reports/{name}.pdf", Connection = "blobs")] Stream pdf, string name)
    {
        logger.LogInformation("Triggered for {ReportId}", name);

        var text = extractor.Extract(pdf);
        var chunks = chunker.Chunk(name, text);

        logger.LogInformation("Report {ReportId}: extracted {Length} characters, {ChunkCount} chunks",
            name, text.Length, chunks.Count);
        
        foreach (var chunk in chunks)
            logger.LogInformation("Chunk {ChunkId} section {Section}, {Length} characters",
                chunk.Id, chunk.Section, chunk.Content.Length);
    }
}
