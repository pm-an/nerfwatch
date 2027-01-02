using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class TidePointConfiguration : IEntityTypeConfiguration<TidePoint>
{
    public void Configure(EntityTypeBuilder<TidePoint> builder)
    {
        builder.ToTable("tide_points");
        builder.HasKey(point => point.At);
        builder.Property(point => point.At).HasColumnName("at");
        builder.Property(point => point.Height).HasColumnName("height");
        builder.HasData(
            Point(1, 0, 20, 0.6m),
            Point(1, 6, 30, 4.4m),
            Point(1, 12, 45, 0.8m),
            Point(1, 18, 55, 4.2m),
            Point(2, 1, 5, 0.7m),
            Point(2, 7, 15, 4.3m),
            Point(2, 13, 30, 0.9m),
            Point(2, 19, 40, 4.1m),
            Point(3, 1, 50, 0.8m),
            Point(3, 8, 0, 4.2m),
            Point(3, 14, 15, 1.0m),
            Point(3, 20, 25, 4.0m),
            Point(4, 2, 35, 0.9m));
    }

    private static TidePoint Point(int dayOfMarch, int hour, int minute, decimal height) =>
        new(new DateTimeOffset(2027, 3, dayOfMarch, hour, minute, 0, TimeSpan.Zero), height);
}
