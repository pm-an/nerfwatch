using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class CallEventConfiguration : IEntityTypeConfiguration<CallEvent>
{
    public void Configure(EntityTypeBuilder<CallEvent> builder)
    {
        builder.ToTable("call_events");
        builder.HasOne(change => change.Call).WithMany().HasForeignKey("CallId").IsRequired().OnDelete(DeleteBehavior.Restrict);
        builder.Property(change => change.Kind).HasConversion<string>().HasMaxLength(20);
    }
}
