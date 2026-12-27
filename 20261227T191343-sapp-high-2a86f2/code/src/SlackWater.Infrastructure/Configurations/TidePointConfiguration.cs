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
        builder.HasData(
            March(1, 0, 20, 0.6m),
            March(1, 6, 30, 4.4m),
            March(1, 12, 45, 0.8m),
            March(1, 18, 55, 4.2m),
            March(2, 1, 5, 0.7m),
            March(2, 7, 15, 4.3m),
            March(2, 13, 30, 0.9m),
            March(2, 19, 40, 4.1m),
            March(3, 1, 50, 0.8m),
            March(3, 8, 0, 4.2m),
            March(3, 14, 15, 1.0m),
            March(3, 20, 25, 4.0m),
            March(4, 2, 35, 0.9m));
    }

    private static TidePoint March(int day, int hour, int minute, decimal height) =>
        new(new DateTimeOffset(2027, 3, day, hour, minute, 0, TimeSpan.Zero), height);
}
