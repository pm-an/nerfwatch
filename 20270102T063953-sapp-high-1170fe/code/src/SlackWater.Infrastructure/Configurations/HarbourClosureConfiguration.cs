using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class HarbourClosureConfiguration : IEntityTypeConfiguration<HarbourClosure>
{
    public void Configure(EntityTypeBuilder<HarbourClosure> builder)
    {
        builder.ToTable("closures");
        builder.Property(closure => closure.Id).HasColumnName("id");
        builder.Property(closure => closure.PublicId).HasColumnName("public_id");
        builder.Property(closure => closure.From).HasColumnName("from");
        builder.Property(closure => closure.To).HasColumnName("to");
        builder.Property(closure => closure.Reason).HasColumnName("reason");
        builder.HasIndex(closure => closure.PublicId).IsUnique();
        builder.HasIndex(closure => closure.To);
    }
}
