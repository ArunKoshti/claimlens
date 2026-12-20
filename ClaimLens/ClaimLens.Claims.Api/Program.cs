using ClaimLens.Claims.Api.Data;
using ClaimLens.Claims.Api.Data.Seeding;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

var seedPath = builder.Configuration["SeedData:ReportsPath"];
var filingWindowDays = builder.Configuration.GetValue("Claims:FilingWindowDays", 30);

builder.AddSqlServerDbContext<ClaimsDbContext>("claimsdb", configureDbContextOptions: options =>
{
    if (!string.IsNullOrWhiteSpace(seedPath))
        options.UseAsyncSeeding((ctx, _, ct) => ReportSeeder.SeedAsync(ctx, seedPath, filingWindowDays, ct));
});

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
    await db.Database.MigrateAsync();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
