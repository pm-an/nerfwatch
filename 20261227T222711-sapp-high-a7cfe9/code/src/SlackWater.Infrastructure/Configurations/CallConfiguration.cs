using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Domain.Calls;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class CallConfiguration : IEntityTypeConfiguration<ShipCall>
{
    public void Configure(EntityTypeBuilder<ShipCall> builder)
    {
        builder.ToTable("calls");
        builder.HasIndex(call => call.PublicId).IsUnique();
        builder.HasIndex(call => new { call.Status, call.PlannedArrival });
        builder.Property(call => call.Status).HasConversion<string>();
    }
}

internal sealed class CallEventConfiguration : IEntityTypeConfiguration<CallEvent>
{
    public void Configure(EntityTypeBuilder<CallEvent> builder)
    {
        builder.ToTable("call_events");
        builder.HasOne(line => line.Call).WithMany().HasForeignKey(line => line.CallId);
        builder.Property(line => line.Kind).HasConversion<string>();
    }
}
