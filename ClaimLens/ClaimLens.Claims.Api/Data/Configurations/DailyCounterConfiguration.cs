using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimLens.Claims.Api.Data.Configurations;

public class DailyCounterConfiguration : IEntityTypeConfiguration<DailyCounter>
{
    public void Configure(EntityTypeBuilder<DailyCounter> builder)
    {
        builder.HasKey(d => new { d.Prefix, d.Date });
        builder.Property(d => d.Prefix).HasMaxLength(4);
    }
}
