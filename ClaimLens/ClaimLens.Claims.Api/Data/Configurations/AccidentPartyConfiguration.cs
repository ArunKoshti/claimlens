using ClaimLens.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimLens.Claims.Api.Data.Configurations;

public class AccidentPartyConfiguration : IEntityTypeConfiguration<AccidentParty>
{
    public void Configure(EntityTypeBuilder<AccidentParty> builder)
    {
        // The row is identified by (AccidentId, PartyId, Role); the entity's Id is not persisted.
        builder.Ignore(ap => ap.Id);
        builder.HasKey(ap => new { ap.AccidentId, ap.PartyId, ap.Role });

        builder.Property(ap => ap.Role).HasConversion<string>().HasMaxLength(30);
        builder.Property(ap => ap.InjuryNotes);
        builder.Property(ap => ap.Statement);

        builder.HasOne<Party>()
            .WithMany()
            .HasForeignKey(ap => ap.PartyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Vehicle>()
            .WithMany()
            .HasForeignKey(ap => ap.VehicleId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
