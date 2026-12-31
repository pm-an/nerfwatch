using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Common;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class AnnouncedClosureConfiguration : IEntityTypeConfiguration<AnnouncedClosure>
{
    public void Configure(EntityTypeBuilder<AnnouncedClosure> builder)
    {
        builder.ToTable("closures");
        builder.HasIndex(closure => closure.PublicId).IsUnique();
        builder.HasIndex(closure => closure.From);
        builder.Property(closure => closure.From).HasColumnName("starts_at");
        builder.Property(closure => closure.To).HasColumnName("ends_at");
        builder.Property(closure => closure.Reason).HasMaxLength(200);
    }
}
