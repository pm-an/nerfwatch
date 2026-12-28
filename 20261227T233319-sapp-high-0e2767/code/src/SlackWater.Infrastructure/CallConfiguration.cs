using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Domain;

namespace SlackWater.Infrastructure;

internal sealed class CallConfiguration :
    IEntityTypeConfiguration<ShipCall>,
    IEntityTypeConfiguration<CallEvent>,
    IEntityTypeConfiguration<OutboxMessage>
{
    private const string CallKey = "CallId";

    public void Configure(EntityTypeBuilder<ShipCall> builder)
    {
        builder.ToTable("calls");
        builder.HasIndex(call => call.PublicId).IsUnique();
        builder.HasIndex(call => new { call.Status, call.PlannedArrival });
        builder.Property(call => call.Status).HasConversion<string>();
        builder.Property(call => call.Revision).IsConcurrencyToken();
        builder.HasOne<Berth>().WithMany().HasForeignKey(call => call.PlannedBerth);
        builder.HasMany(call => call.Events).WithOne(change => change.Call).HasForeignKey(CallKey).IsRequired();
    }

    public void Configure(EntityTypeBuilder<CallEvent> builder)
    {
        builder.ToTable("call_events");
        builder.Property(change => change.Kind).HasConversion<string>();
    }

    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasIndex(message => message.MessageId).IsUnique();
        builder.Property(message => message.Payload).HasColumnType("jsonb");
    }
}
