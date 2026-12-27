using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Calls;
using SlackWater.Application.Persistence;

namespace SlackWater.Infrastructure.Persistence;

internal sealed class BerthConfiguration : IEntityTypeConfiguration<BerthEntity>
{
    public void Configure(EntityTypeBuilder<BerthEntity> builder)
    {
        builder.ToTable("berths");
        builder.HasIndex(berth => berth.Code).IsUnique();
    }
}

internal sealed class TideConfiguration : IEntityTypeConfiguration<TideEntity>
{
    public void Configure(EntityTypeBuilder<TideEntity> builder)
    {
        builder.ToTable("tide_points");
        builder.HasIndex(tide => tide.At).IsUnique();
    }
}

internal sealed class RulesConfiguration : IEntityTypeConfiguration<RulesEntity>
{
    public void Configure(EntityTypeBuilder<RulesEntity> builder)
    {
        builder.ToTable("harbour_rules");
        builder.HasIndex(rules => rules.ValidFrom).IsUnique();
    }
}

internal sealed class ClosureConfiguration : IEntityTypeConfiguration<ClosureEntity>
{
    public void Configure(EntityTypeBuilder<ClosureEntity> builder)
    {
        builder.ToTable("closures");
        builder.HasIndex(closure => closure.PublicId).IsUnique();
    }
}

internal sealed class ShipCallConfiguration : IEntityTypeConfiguration<ShipCall>
{
    public void Configure(EntityTypeBuilder<ShipCall> builder)
    {
        builder.ToTable("ship_calls");
        builder.HasIndex(call => call.PublicId).IsUnique();
        builder.HasIndex(call => call.Status);
        builder.Property(call => call.VesselName).HasMaxLength(CallLimits.LongestName);
        builder.Property(call => call.Status).HasConversion<string>();
        builder.Ignore(call => call.Stay);
    }
}

internal sealed class CallEventConfiguration : IEntityTypeConfiguration<CallEvent>
{
    public void Configure(EntityTypeBuilder<CallEvent> builder)
    {
        builder.ToTable("call_events");
        builder.HasOne(callEvent => callEvent.Call).WithMany().HasForeignKey(callEvent => callEvent.CallId);
        builder.Property(callEvent => callEvent.Kind).HasConversion<string>();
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
