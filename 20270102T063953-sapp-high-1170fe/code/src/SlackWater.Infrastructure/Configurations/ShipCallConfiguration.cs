using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class ShipCallConfiguration : IEntityTypeConfiguration<ShipCall>
{
    public void Configure(EntityTypeBuilder<ShipCall> builder)
    {
        builder.ToTable("calls");
        builder.Property(call => call.Id).HasColumnName("id");
        builder.Property(call => call.PublicId).HasColumnName("public_id");
        builder.Property(call => call.VesselName).HasColumnName("vessel_name");
        builder.Property(call => call.Length).HasColumnName("length");
        builder.Property(call => call.Draught).HasColumnName("draught");
        builder.Property(call => call.NeedsShorePower).HasColumnName("needs_shore_power");
        builder.Property(call => call.RequestedArrival).HasColumnName("requested_arrival");
        builder.Property(call => call.StayMinutes).HasColumnName("stay_minutes");
        builder.Property(call => call.Priority).HasColumnName("priority");
        builder.Property(call => call.Status).HasColumnName("status").HasConversion<string>();
        builder.Property(call => call.PlannedBerth).HasColumnName("planned_berth");
        builder.Property(call => call.PlannedArrival).HasColumnName("planned_arrival");
        builder.Property(call => call.Revision).HasColumnName("revision");
        builder.HasOne<Berth>().WithMany().HasForeignKey(call => call.PlannedBerth);
        builder.HasIndex(call => call.PublicId).IsUnique();
        builder.HasIndex(call => new { call.Status, call.PlannedArrival });
    }
}
