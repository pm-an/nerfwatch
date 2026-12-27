using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Persistence.Configurations;

internal sealed class BerthConfiguration : IEntityTypeConfiguration<Berth>
{
    public const int CodeLength = 20;

    public void Configure(EntityTypeBuilder<Berth> builder)
    {
        builder.ToTable("berths");
        builder.HasKey(berth => berth.Code);
        builder.Property(berth => berth.Code).HasColumnName("code").HasMaxLength(CodeLength);
        builder.Property(berth => berth.Length).HasColumnName("length");
        builder.Property(berth => berth.Depth).HasColumnName("depth");
        builder.Property(berth => berth.HasShorePower).HasColumnName("has_shore_power");
    }
}
