using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class BerthConfiguration : IEntityTypeConfiguration<Berth>
{
    public void Configure(EntityTypeBuilder<Berth> builder)
    {
        builder.ToTable("berths");
        builder.HasKey(berth => berth.Code);
        builder.Property(berth => berth.Length);
        builder.Property(berth => berth.Depth);
        builder.Property(berth => berth.HasShorePower);
        builder.HasData(HarbourSeed.Berths);
    }
}

internal sealed class TidePointConfiguration : IEntityTypeConfiguration<TidePoint>
{
    public void Configure(EntityTypeBuilder<TidePoint> builder)
    {
        builder.ToTable("tide_points");
        builder.HasKey(point => point.At);
        builder.Property(point => point.Height);
        builder.HasData(HarbourSeed.Tides);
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
        builder.HasData(HarbourSeed.Rules);
    }
}
