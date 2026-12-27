using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Data;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class HarbourClosureConfiguration : IEntityTypeConfiguration<HarbourClosure>
{
    public void Configure(EntityTypeBuilder<HarbourClosure> builder)
    {
        builder.ToTable("closures");
        builder.HasIndex(closure => closure.PublicId).IsUnique();
    }
}
