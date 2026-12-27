using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Mapping;

internal sealed class BerthMapping : IEntityTypeConfiguration<Berth>
{
    public void Configure(EntityTypeBuilder<Berth> builder)
    {
        builder.ToTable("berths");
        builder.HasKey(berth => berth.Code);
        builder.HasData(HarbourSeed.Berths);
    }
}

internal sealed class TidePointMapping : IEntityTypeConfiguration<TidePoint>
{
    public void Configure(EntityTypeBuilder<TidePoint> builder)
    {
        builder.ToTable("tide_points");
        builder.HasKey(point => point.At);
        builder.HasData(HarbourSeed.TidePoints);
    }
}

internal sealed class HarbourRulesMapping : IEntityTypeConfiguration<HarbourRules>
{
    public void Configure(EntityTypeBuilder<HarbourRules> builder)
    {
        builder.ToTable("harbour_rules");
        builder.HasKey(rules => rules.ValidFrom);
        builder.HasData(HarbourSeed.Rules);
    }
}

internal sealed class HarbourClosureMapping : IEntityTypeConfiguration<HarbourClosure>
{
    public void Configure(EntityTypeBuilder<HarbourClosure> builder)
    {
        builder.ToTable("closures");
        builder.HasIndex(closure => closure.PublicId).IsUnique();
        builder.HasIndex(closure => closure.From);
        builder.Property(closure => closure.Reason).HasMaxLength(200);
    }
}
