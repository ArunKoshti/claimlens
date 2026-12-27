using Azure;
using Azure.Search.Documents.Indexes;
using ClaimLens.Search;
using CommunityToolkit.VectorData.AzureAISearch;

var endpoint = Environment.GetEnvironmentVariable("AzureSearch__Endpoint")
    ?? throw new InvalidOperationException("AzureSearch__Endpoint is missing. Start this from the Aspire dashboard.");
var key = Environment.GetEnvironmentVariable("AzureSearch__Key")
    ?? throw new InvalidOperationException("AzureSearch__Key is missing. Start this from the Aspire dashboard.");

var store = new AzureAISearchVectorStore(new SearchIndexClient(new Uri(endpoint), new AzureKeyCredential(key)));
var chunks = store.GetCollection<string, ReportChunk>("report-chunks");

await chunks.EnsureCollectionExistsAsync();
Console.WriteLine("Index 'report-chunks' is ready.");