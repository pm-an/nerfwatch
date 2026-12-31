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
        builder.Property(berth => berth.Code).HasMaxLength(10);
        builder.HasData(
            new Berth("A", 120, 6.5m, HasShorePower: true),
            new Berth("B", 90, 5.0m, HasShorePower: false),
            new Berth("C", 180, 9.0m, HasShorePower: true));
    }
}
