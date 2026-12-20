using System.Text.Json.Serialization;
using ClaimLens.Claims.Api.Data;
using ClaimLens.Claims.Api.Features.Accidents;
using ClaimLens.Claims.Api.Features.Claims;
using ClaimLens.Claims.Api.Infrastructure;
using ClaimLens.Claims.Api.Data.Seeding;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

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

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<DailyNumberGenerator>();
builder.Services.AddAccidentFeature();
builder.Services.AddClaimFeature();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.MapScalarApiReference();

    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
    await db.Database.MigrateAsync();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
