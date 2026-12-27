using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Mapping;

internal sealed class ShipCallMapping : IEntityTypeConfiguration<ShipCall>
{
    public void Configure(EntityTypeBuilder<ShipCall> builder)
    {
        builder.ToTable("ship_calls");
        builder.HasIndex(call => call.PublicId).IsUnique();
        builder.HasIndex(call => new { call.Status, call.PlannedArrival });
        builder.Property(call => call.VesselName).HasMaxLength(100);
        builder.Property(call => call.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(call => call.Revision).IsConcurrencyToken();
        builder.HasOne<Berth>().WithMany().HasForeignKey(call => call.PlannedBerth);
    }
}

internal sealed class CallEventMapping : IEntityTypeConfiguration<CallEvent>
{
    public void Configure(EntityTypeBuilder<CallEvent> builder)
    {
        builder.ToTable("call_events");
        builder.Property(callEvent => callEvent.Kind).HasConversion<string>().HasMaxLength(20);
        builder.HasOne(callEvent => callEvent.Call).WithMany().IsRequired();
    }
}

internal sealed class OutboxMessageMapping : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.Property(message => message.Kind).HasMaxLength(20);
        builder.Property(message => message.Payload).HasColumnType("jsonb");
    }
}
