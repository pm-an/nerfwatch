using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Domain.Calls;

namespace SlackWater.Infrastructure.Persistence;

internal sealed class CallEventConfiguration : IEntityTypeConfiguration<CallEvent>
{
    public void Configure(EntityTypeBuilder<CallEvent> builder)
    {
        builder.ToTable("call_events");
        builder.HasOne(change => change.Call).WithMany().HasForeignKey("CallId").IsRequired();
        builder.Property(change => change.Kind).HasConversion<string>();
    }
}
