using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Entities;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class ShipCallConfiguration : IEntityTypeConfiguration<ShipCall>
{
    public void Configure(EntityTypeBuilder<ShipCall> builder)
    {
        builder.ToTable("calls");
        builder.Property(call => call.PublicId);
        builder.Property(call => call.Status).HasConversion<string>();
        builder.HasIndex(call => call.PublicId).IsUnique();
        builder.HasIndex(call => new { call.Status, call.PlannedArrival });
        builder.HasOne<Berth>().WithMany().HasForeignKey(call => call.PlannedBerth);
    }
}

internal sealed class CallEventConfiguration : IEntityTypeConfiguration<CallEvent>
{
    public void Configure(EntityTypeBuilder<CallEvent> builder)
    {
        builder.ToTable("call_events");
        builder.Property(entry => entry.Kind).HasConversion<string>();
        builder.HasOne(entry => entry.Call).WithMany().HasForeignKey(entry => entry.CallId).IsRequired();
    }
}

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.Property(message => message.Payload).HasColumnType("jsonb");
    }
}
