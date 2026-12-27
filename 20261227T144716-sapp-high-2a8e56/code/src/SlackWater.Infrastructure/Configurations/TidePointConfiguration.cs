using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class TidePointConfiguration : IEntityTypeConfiguration<TidePoint>
{
    public void Configure(EntityTypeBuilder<TidePoint> builder)
    {
        builder.ToTable("tide_points");
        builder.HasKey(tide => tide.At);
        builder.Property(tide => tide.At).HasColumnName("at");
        builder.Property(tide => tide.Height).HasColumnName("height");
        builder.HasData(HarbourSeed.Tides);
    }
}
