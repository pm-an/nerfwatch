using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Infrastructure;

internal sealed class CallModel :
    IEntityTypeConfiguration<ShipCall>,
    IEntityTypeConfiguration<CallEvent>,
    IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<ShipCall> builder)
    {
        builder.ToTable("ship_calls");
        builder.Property(call => call.Id).ValueGeneratedNever();
        builder.Property(call => call.VesselName).HasMaxLength(100);
        builder.Property(call => call.Status).HasConversion<string>();
        builder.Property(call => call.Revision).IsConcurrencyToken();
        builder.HasOne<Berth>().WithMany().HasForeignKey(call => call.PlannedBerth);
        builder.HasMany(call => call.History).WithOne().HasForeignKey(entry => entry.CallId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(call => new { call.Status, call.PlannedArrival });
    }

    public void Configure(EntityTypeBuilder<CallEvent> builder)
    {
        builder.ToTable("call_events");
        builder.Property<long>(StorageNames.EventNumber);
        builder.HasKey(StorageNames.EventNumber);
        builder.Property(entry => entry.Kind).HasConversion<string>();
    }

    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        const string Number = "Number";
        builder.ToTable("outbox_messages");
        builder.Property<long>(Number);
        builder.HasKey(Number);
        builder.Property(message => message.Payload).HasColumnType("jsonb");
    }
}
