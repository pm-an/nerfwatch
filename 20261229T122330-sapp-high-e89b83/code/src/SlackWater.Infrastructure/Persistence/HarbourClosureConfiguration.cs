using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Common;

namespace SlackWater.Infrastructure.Persistence;

internal sealed class HarbourClosureConfiguration : IEntityTypeConfiguration<HarbourClosure>
{
    public void Configure(EntityTypeBuilder<HarbourClosure> builder)
    {
        builder.ToTable("closures");
        builder.HasKey(closure => closure.Id);
        builder.HasIndex(closure => closure.PublicId).IsUnique();
    }
}
