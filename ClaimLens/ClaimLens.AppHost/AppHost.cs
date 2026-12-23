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
builder.AddDotnetProject("claims-assistant-api", "../ClaimLens.Assistant.Api/ClaimLens.Assistant.Api.csproj")
        .WithEnvironment("GitHubModels__Token", githubToken)
        .WithReference(claimsApi)
        .WaitFor(claimsApi);

builder.Build().Run();
