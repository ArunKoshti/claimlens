using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ClaimLens.Claims.Api.Data;

// Lets "dotnet ef" create the context without Aspire running.
// The connection string is a placeholder and is never used at runtime.
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ClaimsDbContext>
{
    public ClaimsDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ClaimsDbContext>()
            .UseSqlServer("Server=localhost,1433;Database=claimsdb;User Id=sa;Password=Placeholder_123;TrustServerCertificate=True")
            .Options;

        return new ClaimsDbContext(options);
    }
}
