using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Infrastructure;

internal sealed class ShipCallConfiguration : IEntityTypeConfiguration<ShipCall>
{
    public void Configure(EntityTypeBuilder<ShipCall> builder)
    {
        builder.ToTable("calls");
        builder.Property<long>("Id");
        builder.HasKey("Id");
        builder.HasIndex(call => call.PublicId).IsUnique();
        builder.HasIndex(call => new { call.Status, call.PlannedArrival });
        builder.Property(call => call.Status).HasConversion<string>();
        builder.Property(call => call.Revision).IsConcurrencyToken();
    }
}

internal sealed class BerthConfiguration : IEntityTypeConfiguration<Berth>
{
    public void Configure(EntityTypeBuilder<Berth> builder)
    {
        builder.ToTable("berths");
        builder.HasKey(berth => berth.Code);
        builder.Property(berth => berth.Length);
        builder.Property(berth => berth.Depth);
        builder.Property(berth => berth.HasShorePower);
    }
}

internal sealed class TidePointConfiguration : IEntityTypeConfiguration<TidePoint>
{
    public void Configure(EntityTypeBuilder<TidePoint> builder)
    {
        builder.ToTable("tide_points");
        builder.HasKey(point => point.At);
        builder.Property(point => point.Height);
    }
}

internal sealed class HarbourRulesConfiguration : IEntityTypeConfiguration<HarbourRules>
{
    public void Configure(EntityTypeBuilder<HarbourRules> builder)
    {
        builder.ToTable("harbour_rules");
        builder.HasKey(rules => rules.ValidFrom);
        builder.Property(rules => rules.ChannelDepth);
        builder.Property(rules => rules.UnderKeelClearance);
        builder.Property(rules => rules.BerthClearance);
        builder.Property(rules => rules.Turnaround);
        builder.Property(rules => rules.Transit);
    }
}

internal sealed class ClosureConfiguration : IEntityTypeConfiguration<ClosureRecord>
{
    public void Configure(EntityTypeBuilder<ClosureRecord> builder)
    {
        builder.ToTable("closures");
        builder.Property<long>("Id");
        builder.HasKey("Id");
        builder.HasIndex(closure => closure.PublicId).IsUnique();
        builder.HasIndex(closure => closure.From);
    }
}

internal sealed class CallEventConfiguration : IEntityTypeConfiguration<CallEvent>
{
    public void Configure(EntityTypeBuilder<CallEvent> builder)
    {
        builder.ToTable("call_events");
        builder.Property(entry => entry.Kind).HasConversion<string>();
        builder.HasOne(entry => entry.Call).WithMany().HasForeignKey("CallId").IsRequired();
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
