using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Closures;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Persistence.Configurations;

internal sealed class RecordedClosureConfiguration : IEntityTypeConfiguration<RecordedClosure>
{
    public void Configure(EntityTypeBuilder<RecordedClosure> builder)
    {
        builder.ToTable("closures");
        builder.Property(closure => closure.Id).HasColumnName("id");
        builder.Property(closure => closure.PublicId).HasColumnName("public_id");
        builder.Property(closure => closure.From).HasColumnName("from");
        builder.Property(closure => closure.To).HasColumnName("to");
        builder.Property(closure => closure.Reason).HasColumnName("reason").HasMaxLength(AddClosureValidator.MaximumReasonLength);
        builder.HasIndex(closure => closure.PublicId).IsUnique();
    }
}
