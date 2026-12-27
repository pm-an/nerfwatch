using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class ShipCallConfiguration : IEntityTypeConfiguration<ShipCall>
{
    public void Configure(EntityTypeBuilder<ShipCall> builder)
    {
        builder.ToTable("calls");
        builder.HasIndex(call => call.PublicId).IsUnique();
        builder.HasIndex(call => new { call.Status, call.PlannedArrival });
        builder.Property(call => call.VesselName).HasMaxLength(100);
        builder.Property(call => call.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(call => call.Revision).IsConcurrencyToken();
        builder.HasOne<Berth>().WithMany().HasForeignKey(call => call.PlannedBerth).OnDelete(DeleteBehavior.Restrict);
    }
}
