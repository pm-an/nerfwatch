using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Domain.Calls;

namespace SlackWater.Infrastructure.Persistence;

internal sealed class CallConfiguration : IEntityTypeConfiguration<ShipCall>
{
    public void Configure(EntityTypeBuilder<ShipCall> builder)
    {
        builder.ToTable("calls");
        builder.HasIndex(call => call.PublicId).IsUnique();
        builder.HasIndex(call => call.Status);
        builder.Property(call => call.Status).HasConversion<string>();
        builder.Property(call => call.Revision).IsConcurrencyToken();
        builder.HasOne<Domain.Berth>().WithMany().HasForeignKey(call => call.PlannedBerth);
    }
}
