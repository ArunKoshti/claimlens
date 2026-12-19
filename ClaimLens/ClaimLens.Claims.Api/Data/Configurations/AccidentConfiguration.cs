using ClaimLens.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimLens.Claims.Api.Data.Configurations;

public class AccidentConfiguration : IEntityTypeConfiguration<Accident>
{
    public void Configure(EntityTypeBuilder<Accident> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.AccidentNumber).HasMaxLength(20).IsRequired();
        builder.HasIndex(a => a.AccidentNumber).IsUnique();

        builder.Property(a => a.City).HasMaxLength(100).IsRequired();
        builder.Property(a => a.State).HasMaxLength(100).IsRequired();
        builder.Property(a => a.Area).HasMaxLength(200).IsRequired();
        builder.Property(a => a.Description).IsRequired();
        builder.Property(a => a.PoliceReportSummary);

        builder.HasIndex(a => new { a.City, a.AccidentAt });

        builder.HasMany(a => a.Parties)
            .WithOne()
            .HasForeignKey(p => p.AccidentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(a => a.Parties).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
