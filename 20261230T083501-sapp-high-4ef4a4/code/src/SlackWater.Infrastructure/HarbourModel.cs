using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Infrastructure;

internal sealed class HarbourModel :
    IEntityTypeConfiguration<Berth>,
    IEntityTypeConfiguration<TidePoint>,
    IEntityTypeConfiguration<HarbourRules>,
    IEntityTypeConfiguration<HarbourClosure>
{
    public void Configure(EntityTypeBuilder<Berth> builder)
    {
        builder.ToTable("berths");
        builder.HasKey(berth => berth.Code);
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
        builder.Property(closure => closure.Id).ValueGeneratedNever();
        builder.Property(closure => closure.Reason).HasMaxLength(200);
    }
}
