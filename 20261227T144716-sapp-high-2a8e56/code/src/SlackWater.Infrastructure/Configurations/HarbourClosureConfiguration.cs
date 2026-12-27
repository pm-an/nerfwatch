using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Storage;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class HarbourClosureConfiguration : IEntityTypeConfiguration<HarbourClosure>
{
    public void Configure(EntityTypeBuilder<HarbourClosure> builder)
    {
        builder.ToTable("closures");
        builder.HasKey(closure => closure.Id);
        builder.Property(closure => closure.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(closure => closure.PublicId).HasColumnName("public_id");
        builder.Property(closure => closure.From).HasColumnName("closed_from");
        builder.Property(closure => closure.To).HasColumnName("closed_to");
        builder.Property(closure => closure.Reason).HasColumnName("reason").HasMaxLength(200);
        builder.HasIndex(closure => closure.PublicId).IsUnique();
    }
}
