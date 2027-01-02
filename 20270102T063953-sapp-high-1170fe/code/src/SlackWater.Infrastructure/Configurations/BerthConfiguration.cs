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
        builder.Property(berth => berth.Code).HasColumnName("code");
        builder.Property(berth => berth.Length).HasColumnName("length");
        builder.Property(berth => berth.Depth).HasColumnName("depth");
        builder.Property(berth => berth.HasShorePower).HasColumnName("has_shore_power");
        builder.HasData(
            new Berth("A", 120, 6.5m, true),
            new Berth("B", 90, 5.0m, false),
            new Berth("C", 180, 9.0m, true));
    }
}
