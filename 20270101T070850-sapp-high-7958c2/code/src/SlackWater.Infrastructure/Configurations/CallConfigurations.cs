using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Data;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class ShipCallConfiguration : IEntityTypeConfiguration<ShipCall>
{
    public void Configure(EntityTypeBuilder<ShipCall> builder)
    {
        builder.ToTable("ship_calls");
        builder.HasIndex(call => call.PublicId).IsUnique();
        builder.HasIndex(call => new { call.Status, call.PlannedArrival });
        builder.Property(call => call.VesselName).HasMaxLength(100);
        builder.Property(call => call.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(call => call.Revision).IsConcurrencyToken();
        builder.Ignore(call => call.Visit);
        builder.Ignore(call => call.PlannedStay);
        builder.HasOne<Berth>().WithMany().HasForeignKey(call => call.PlannedBerth).HasPrincipalKey(berth => berth.Code);
        builder.HasMany(call => call.Events).WithOne().HasForeignKey("CallId").IsRequired().OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CallEventConfiguration : IEntityTypeConfiguration<CallEvent>
{
    public void Configure(EntityTypeBuilder<CallEvent> builder)
    {
        builder.ToTable("call_events");
        builder.Property(change => change.Kind).HasConversion<string>().HasMaxLength(20);
    }
}

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasIndex(message => message.PublicId).IsUnique();
        builder.Property(message => message.Type).HasMaxLength(50);
        builder.Property(message => message.Payload).HasColumnType("jsonb");
    }
}
