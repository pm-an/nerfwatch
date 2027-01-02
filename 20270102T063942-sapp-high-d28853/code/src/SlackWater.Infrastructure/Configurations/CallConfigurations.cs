using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class ShipCallConfiguration : IEntityTypeConfiguration<ShipCall>
{
    public void Configure(EntityTypeBuilder<ShipCall> builder)
    {
        builder.ToTable("calls");
        builder.HasIndex(call => call.PublicId).IsUnique();
        builder.HasIndex(call => new { call.Status, call.PlannedArrival });
        builder.Property(call => call.PublicId);
        builder.Property(call => call.VesselName).HasMaxLength(100);
        builder.Property(call => call.Length);
        builder.Property(call => call.Draught);
        builder.Property(call => call.NeedsShorePower);
        builder.Property(call => call.RequestedArrival);
        builder.Property(call => call.Stay);
        builder.Property(call => call.Priority);
        builder.Property(call => call.Status).HasConversion<string>();
        builder.Property(call => call.PlannedBerth);
        builder.Property(call => call.PlannedArrival);
        builder.Property(call => call.Revision);
    }
}

internal sealed class CallEventConfiguration : IEntityTypeConfiguration<CallEvent>
{
    public void Configure(EntityTypeBuilder<CallEvent> builder)
    {
        builder.ToTable("call_events");
        builder.HasOne(entry => entry.Call).WithMany().HasForeignKey(entry => entry.CallId);
        builder.Property(entry => entry.At);
        builder.Property(entry => entry.Kind).HasConversion<string>();
        builder.Property(entry => entry.Details);
    }
}

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.Property(message => message.OccurredAt);
        builder.Property(message => message.Type);
        builder.Property(message => message.Payload).HasColumnType("jsonb");
    }
}

internal sealed class ClosureEntryConfiguration : IEntityTypeConfiguration<ClosureEntry>
{
    public void Configure(EntityTypeBuilder<ClosureEntry> builder)
    {
        builder.ToTable("closures");
        builder.HasIndex(closure => closure.PublicId).IsUnique();
        builder.Property(closure => closure.PublicId);
        builder.Property(closure => closure.From);
        builder.Property(closure => closure.To);
        builder.Property(closure => closure.Reason).HasMaxLength(200);
    }
}
