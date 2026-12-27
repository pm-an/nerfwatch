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
        builder.Property(berth => berth.Code).HasColumnName("code").HasMaxLength(10);
        builder.Property(berth => berth.Length).HasColumnName("length");
        builder.Property(berth => berth.Depth).HasColumnName("depth");
        builder.Property(berth => berth.HasShorePower).HasColumnName("has_shore_power");
        builder.HasData(HarbourSeed.Berths);
    }
}
