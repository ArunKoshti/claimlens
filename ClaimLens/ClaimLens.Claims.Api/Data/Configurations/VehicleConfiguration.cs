using ClaimLens.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimLens.Claims.Api.Data.Configurations;

public class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.HasKey(v => v.Id);

        builder.Property(v => v.PlateNo).HasMaxLength(15).IsRequired();
        builder.HasIndex(v => v.PlateNo).IsUnique();

        builder.Property(v => v.Make).HasMaxLength(100).IsRequired();
        builder.Property(v => v.Model).HasMaxLength(100).IsRequired();
        builder.Property(v => v.VehicleType).HasConversion<string>().HasMaxLength(30);

        builder.HasOne<Party>()
            .WithMany()
            .HasForeignKey(v => v.CurrentOwnerPartyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
