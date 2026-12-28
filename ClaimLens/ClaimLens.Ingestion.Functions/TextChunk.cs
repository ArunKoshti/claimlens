namespace ClaimLens.Ingestion.Functions;

public sealed record TextChunk(
    string Id,
    string ReportId,
    string Section,
    string City,
    DateTimeOffset AccidentDate,
    string Content);
