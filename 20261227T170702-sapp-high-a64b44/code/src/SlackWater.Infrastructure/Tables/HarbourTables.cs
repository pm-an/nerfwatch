using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Tables;

internal sealed class BerthTable : IEntityTypeConfiguration<Berth>
{
    public void Configure(EntityTypeBuilder<Berth> builder)
    {
        builder.ToTable("berths");
        builder.HasKey(berth => berth.Code);
    }
}

internal sealed class TideTable : IEntityTypeConfiguration<TidePoint>
{
    public void Configure(EntityTypeBuilder<TidePoint> builder)
    {
        builder.ToTable("tide_points");
        builder.HasKey(point => point.At);
    }
}

internal sealed class RulesTable : IEntityTypeConfiguration<HarbourRules>
{
    public void Configure(EntityTypeBuilder<HarbourRules> builder)
    {
        builder.ToTable("harbour_rules");
        builder.HasKey(rules => rules.ValidFrom);
    }
}

internal sealed class ClosureTable : IEntityTypeConfiguration<StoredClosure>
{
    public void Configure(EntityTypeBuilder<StoredClosure> builder)
    {
        builder.ToTable("closures");
        builder.HasDatabaseId();
        builder.HasIndex(closure => closure.PublicId).IsUnique();
    }
}
