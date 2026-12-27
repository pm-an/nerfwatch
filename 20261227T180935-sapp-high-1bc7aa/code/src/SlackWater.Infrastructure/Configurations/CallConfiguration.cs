using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class ShipCallConfiguration : IEntityTypeConfiguration<ShipCall>
{
    public void Configure(EntityTypeBuilder<ShipCall> builder)
    {
        builder.ToTable("calls");
        builder.HasIndex(call => call.PublicId).IsUnique();
        builder.HasIndex(call => new { call.Status, call.PlannedArrival });
        builder.Property(call => call.Status).HasConversion<string>();
        builder.Property(call => call.Revision).IsConcurrencyToken();
        builder.HasOne<Berth>().WithMany().HasForeignKey(call => call.PlannedBerth);
    }
}

internal sealed class CallEventConfiguration : IEntityTypeConfiguration<CallEvent>
{
    public void Configure(EntityTypeBuilder<CallEvent> builder)
    {
        builder.ToTable("call_events");
        builder.Property(callEvent => callEvent.Kind).HasConversion<string>();
        builder.HasOne(callEvent => callEvent.Call).WithMany().OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasIndex(message => message.MessageId).IsUnique();
        builder.Property(message => message.Payload).HasColumnType("jsonb");
    }
}
