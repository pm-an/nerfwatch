using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class HarbourConfiguration :
    IEntityTypeConfiguration<Berth>,
    IEntityTypeConfiguration<TidePoint>,
    IEntityTypeConfiguration<HarbourRules>,
    IEntityTypeConfiguration<HarbourClosure>
{
    public void Configure(EntityTypeBuilder<Berth> builder)
    {
        builder.ToTable("berths");
        builder.HasKey(berth => berth.Code);
        builder.Property(berth => berth.Code).HasMaxLength(10);
    }

    public void Configure(EntityTypeBuilder<TidePoint> builder)
    {
        builder.ToTable("tide_points");
        builder.HasKey(point => point.At);
    }

    public void Configure(EntityTypeBuilder<HarbourRules> builder)
    {
        builder.ToTable("harbour_rules");
        builder.HasKey(version => version.ValidFrom);
    }

    public void Configure(EntityTypeBuilder<HarbourClosure> builder)
    {
        builder.ToTable("closures");
        builder.Property(closure => closure.Reason).HasMaxLength(200);
        builder.HasIndex(closure => closure.PublicId).IsUnique();
        builder.HasIndex(closure => new { closure.From, closure.To });
    }
}
