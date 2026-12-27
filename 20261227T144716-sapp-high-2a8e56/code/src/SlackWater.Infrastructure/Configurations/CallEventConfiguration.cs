using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Storage;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class CallEventConfiguration : IEntityTypeConfiguration<CallEvent>
{
    private const string CallId = "CallId";

    public void Configure(EntityTypeBuilder<CallEvent> builder)
    {
        builder.ToTable("call_events");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property<long>(CallId).HasColumnName("call_id");
        builder.Property(entry => entry.At).HasColumnName("at");
        builder.Property(entry => entry.Kind).HasColumnName("kind").HasConversion<string>().HasMaxLength(20);
        builder.Property(entry => entry.Details).HasColumnName("details");
        builder.HasOne(entry => entry.Call).WithMany().HasForeignKey(CallId).OnDelete(DeleteBehavior.Restrict);
    }
}
