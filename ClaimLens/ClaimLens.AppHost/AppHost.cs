var builder = DistributedApplication.CreateBuilder(args);

var sql = builder.AddSqlServer("sql", port: 14330)
                 .WithDataVolume()
                 .WithLifetime(ContainerLifetime.Persistent);

var claimsDb = sql.AddDatabase("claimsdb");

var claimsApi = builder.AddDotnetProject("claims-api", "../ClaimLens.Claims.Api/ClaimLens.Claims.Api.csproj");

claimsApi.WithReference(claimsDb)
   .WaitFor(claimsDb)
   .WithEnvironment("SeedData__ReportsPath",Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", "..", "data", "reports")));


var githubToken = builder.AddParameter("github-token", secret: true);
var azureOpenaiKey = builder.AddParameter("azure-openai-key", secret: true);
var azureOpenaiEndpoint = builder.AddParameter("azure-openai-endpoint", secret: true);
var searchEndpoint = builder.AddParameter("azure-search-endpoint", secret: true);
var searchKey = builder.AddParameter("azure-search-key", secret: true);

builder.AddDotnetProject("claims-assistant-api", "../ClaimLens.Assistant.Api/ClaimLens.Assistant.Api.csproj")
        .WithEnvironment("GitHubModels__Token", githubToken)
        .WithEnvironment("AzureOpenAI__Key", azureOpenaiKey)
        .WithEnvironment("AzureOpenAI__Endpoint", azureOpenaiEndpoint)
        .WithEnvironment("AzureOpenAI__EmbeddingDeployment", "text-embedding-3-small")
        .WithEnvironment("AzureSearch__Endpoint", searchEndpoint)
        .WithEnvironment("AzureSearch__Key", searchKey)
        .WithEnvironment("RagTestQuestionsPath", Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", "..", "docs", "rag-test-questions.json")))
        .WithReference(claimsApi)
        .WaitFor(claimsApi);

var storage = builder.AddAzureStorage("storage")
    .RunAsEmulator(azurite => azurite
        .WithDataVolume()
        .WithLifetime(ContainerLifetime.Persistent));

var blobs = storage.AddBlobs("blobs");

builder.AddDotnetProject("pdf-generator", "../ClaimLens.PdfGenerator/ClaimLens.PdfGenerator/ClaimLens.PdfGenerator.csproj")    
    .WithReference(blobs)
    .WaitFor(blobs)
    .WithExplicitStart();

builder.AddDotnetProject("index-setup", "../ClaimLens.IndexSetup/ClaimLens.IndexSetup.csproj")
    .WithEnvironment("AzureSearch__Endpoint", searchEndpoint)
    .WithEnvironment("AzureSearch__Key", searchKey)
    .WithExplicitStart();

builder.AddAzureFunctionsProject("ingestion",
        "../ClaimLens.Ingestion.Functions/ClaimLens.Ingestion.Functions.csproj")
    .WithHostStorage(storage)
    .WithReference(blobs)
    .WithEnvironment("AzureOpenAI__Key", azureOpenaiKey)
    .WithEnvironment("AzureOpenAI__Endpoint", azureOpenaiEndpoint)
    .WithEnvironment("AzureOpenAI__EmbeddingDeployment", "text-embedding-3-small")
    .WithEnvironment("AzureSearch__Endpoint", searchEndpoint)
    .WithEnvironment("AzureSearch__Key", searchKey)
    .WaitFor(blobs);

builder.Build().Run();
