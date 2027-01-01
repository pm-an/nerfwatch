using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class BerthConfiguration : IEntityTypeConfiguration<Berth>
{
    public void Configure(EntityTypeBuilder<Berth> builder)
    {
        builder.ToTable("berths");
        builder.HasInternalId();
        builder.HasAlternateKey(berth => berth.Code);
    }
}

internal sealed class TidePointConfiguration : IEntityTypeConfiguration<TidePoint>
{
    public void Configure(EntityTypeBuilder<TidePoint> builder)
    {
        builder.ToTable("tide_points");
        builder.HasInternalId();
        builder.HasIndex(point => point.At).IsUnique();
    }
}

internal sealed class RulesConfiguration : IEntityTypeConfiguration<HarbourRules>
{
    public void Configure(EntityTypeBuilder<HarbourRules> builder)
    {
        builder.ToTable("harbour_rules");
        builder.HasInternalId();
        builder.HasIndex(rules => rules.ValidFrom).IsUnique();
    }
}

internal sealed class ClosureConfiguration : IEntityTypeConfiguration<AnnouncedClosure>
{
    public void Configure(EntityTypeBuilder<AnnouncedClosure> builder)
    {
        builder.ToTable("closures");
        builder.HasInternalId();
        builder.HasIndex(closure => closure.PublicId).IsUnique();
        builder.HasIndex(closure => new { closure.From, closure.To });
        builder.Property(closure => closure.Reason).HasMaxLength(200);
    }
}
