using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Data;

namespace SlackWater.Infrastructure;

internal static class ColumnSizes
{
    public const int Enum = 20;
}

internal sealed class CallConfiguration : IEntityTypeConfiguration<ShipCall>
{
    public void Configure(EntityTypeBuilder<ShipCall> builder)
    {
        builder.ToTable("calls");
        builder.HasIndex(call => call.PublicId).IsUnique();
        builder.HasIndex(call => new { call.Status, call.PlannedArrival });
        builder.Property(call => call.VesselName);
        builder.Property(call => call.Length);
        builder.Property(call => call.Draught);
        builder.Property(call => call.NeedsShorePower);
        builder.Property(call => call.RequestedArrival);
        builder.Property(call => call.StayMinutes);
        builder.Property(call => call.Priority);
        builder.Property(call => call.Status).HasConversion<string>().HasMaxLength(ColumnSizes.Enum);
        builder.Property(call => call.PlannedBerth);
        builder.Property(call => call.PlannedArrival);
        builder.Property(call => call.Revision);
        builder.Ignore(call => call.Stay);
    }
}

internal sealed class CallEventConfiguration : IEntityTypeConfiguration<CallEvent>
{
    public void Configure(EntityTypeBuilder<CallEvent> builder)
    {
        builder.ToTable("call_events");
        builder.HasOne(entry => entry.Call).WithMany(call => call.Events).HasForeignKey("CallId").IsRequired();
        builder.Property(entry => entry.At);
        builder.Property(entry => entry.Kind).HasConversion<string>().HasMaxLength(ColumnSizes.Enum);
        builder.Property(entry => entry.Details);
    }
}

internal sealed class OutboxConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.Property(message => message.OccurredAt);
        builder.Property(message => message.Type).HasMaxLength(ColumnSizes.Enum);
        builder.Property(message => message.Payload).HasColumnType("jsonb");
    }
}

internal sealed class ClosureConfiguration : IEntityTypeConfiguration<ClosureEntry>
{
    public void Configure(EntityTypeBuilder<ClosureEntry> builder)
    {
        builder.ToTable("closures");
        builder.HasIndex(closure => closure.PublicId).IsUnique();
        builder.HasIndex(closure => closure.From);
        builder.Property(closure => closure.To);
        builder.Property(closure => closure.Reason);
    }
}
