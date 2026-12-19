using ClaimLens.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClaimLens.Claims.Api.Data;

public class ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : DbContext(options)
{
    public DbSet<Accident> Accidents => Set<Accident>();
    public DbSet<Party> Parties => Set<Party>();
    public DbSet<AccidentParty> AccidentParties => Set<AccidentParty>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Policy> Policies => Set<Policy>();
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<ClaimStatusHistory> ClaimStatusHistories => Set<ClaimStatusHistory>();
    public DbSet<DailyCounter> DailyCounters => Set<DailyCounter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClaimsDbContext).Assembly);
}
