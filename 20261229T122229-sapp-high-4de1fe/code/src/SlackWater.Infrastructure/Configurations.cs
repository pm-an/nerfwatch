using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Data;

namespace SlackWater.Infrastructure;

internal sealed class BerthConfiguration : IEntityTypeConfiguration<BerthEntity>
{
    public void Configure(EntityTypeBuilder<BerthEntity> builder)
    {
        builder.ToTable("berths");
        builder.HasAlternateKey(berth => berth.Code);
    }
}

internal sealed class CallConfiguration : IEntityTypeConfiguration<CallEntity>
{
    public void Configure(EntityTypeBuilder<CallEntity> builder)
    {
        builder.ToTable("calls");
        builder.Ignore(call => call.Stay);
        builder.HasIndex(call => call.PublicId).IsUnique();
        builder.HasIndex(call => new { call.Status, call.PlannedArrival });
        builder.Property(call => call.Status).HasConversion<string>();
        builder.HasOne<BerthEntity>().WithMany().HasForeignKey(call => call.PlannedBerth).HasPrincipalKey(berth => berth.Code);
    }
}

internal sealed class TidePointConfiguration : IEntityTypeConfiguration<TidePointEntity>
{
    public void Configure(EntityTypeBuilder<TidePointEntity> builder)
    {
        builder.ToTable("tide_points");
        builder.HasIndex(tide => tide.At).IsUnique();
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

internal sealed class RulesConfiguration : IEntityTypeConfiguration<RulesEntity>
{
    public void Configure(EntityTypeBuilder<RulesEntity> builder)
    {
        builder.ToTable("harbour_rules");
        builder.HasIndex(rules => rules.ValidFrom).IsUnique();
    }
}

internal sealed class CallEventConfiguration : IEntityTypeConfiguration<CallEventEntity>
{
    public void Configure(EntityTypeBuilder<CallEventEntity> builder)
    {
        builder.ToTable("call_events");
        builder.Property(entry => entry.Kind).HasConversion<string>();
    }
}

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessageEntity>
{
    public void Configure(EntityTypeBuilder<OutboxMessageEntity> builder)
    {
        builder.ToTable("outbox_messages");
        builder.Property(message => message.Type).HasConversion<string>();
        builder.Property(message => message.Payload).HasColumnType("jsonb");
    }
}
