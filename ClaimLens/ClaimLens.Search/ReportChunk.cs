using Microsoft.Extensions.VectorData;

namespace ClaimLens.Search;

public sealed class ReportChunk
{
    [VectorStoreKey]
    public required string Id { get; set; }

    [VectorStoreData(IsIndexed = true)]          // filter
    public required string ReportId { get; set; }

    [VectorStoreData(IsFullTextIndexed = true)]  // keyword search
    public required string Content { get; set; }

    [VectorStoreVector(1536, DistanceFunction = DistanceFunction.CosineSimilarity)]
    public ReadOnlyMemory<float> ContentVector { get; set; }
    
    [VectorStoreData(IsIndexed = true)]          // filter
    public required string Section { get; set; }

    [VectorStoreData(IsIndexed = true)]          // filter
    public required string City { get; set; }

    [VectorStoreData(IsIndexed = true)]          // filter
    public required DateTimeOffset AccidentDate { get; set; }

}