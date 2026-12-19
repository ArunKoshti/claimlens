using ClaimLens.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimLens.Claims.Api.Data.Configurations;

public class ClaimConfiguration : IEntityTypeConfiguration<Claim>
{
    public void Configure(EntityTypeBuilder<Claim> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.ClaimNumber).HasMaxLength(20).IsRequired();
        builder.HasIndex(c => c.ClaimNumber).IsUnique();

        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(30);
        builder.HasIndex(c => c.Status);

        builder.Property(c => c.ClaimedAmount).HasColumnType("decimal(18,2)");
        builder.Property(c => c.ApprovedAmount).HasColumnType("decimal(18,2)");

        builder.Property(c => c.DamageNotes).IsRequired();
        builder.Property(c => c.SurveyorNotes);

        builder.Property<byte[]>("RowVersion").IsRowVersion();

        builder.HasOne(c => c.Accident)
            .WithMany()
            .HasForeignKey(c => c.AccidentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Policy)
            .WithMany()
            .HasForeignKey(c => c.PolicyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Party>()
            .WithMany()
            .HasForeignKey(c => c.ClaimantPartyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Claim>()
            .WithMany()
            .HasForeignKey(c => c.PreviousClaimId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(c => c.History)
            .WithOne()
            .HasForeignKey(h => h.ClaimId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(c => c.History).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
