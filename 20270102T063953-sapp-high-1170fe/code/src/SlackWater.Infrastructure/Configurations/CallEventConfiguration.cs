using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Domain.Calls;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class CallEventConfiguration : IEntityTypeConfiguration<CallEvent>
{
    public void Configure(EntityTypeBuilder<CallEvent> builder)
    {
        builder.ToTable("call_events");
        builder.Property(item => item.Id).HasColumnName("id");
        builder.Property(item => item.At).HasColumnName("at");
        builder.Property(item => item.Kind).HasColumnName("kind").HasConversion<string>();
        builder.Property(item => item.Details).HasColumnName("details");
        builder.Property<long>("CallId").HasColumnName("call_id");
        builder.HasOne(item => item.Call).WithMany(call => call.Events).HasForeignKey("CallId").OnDelete(DeleteBehavior.Restrict);
    }
}
