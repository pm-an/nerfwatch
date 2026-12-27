using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Persistence.Configurations;

internal sealed class CallEventConfiguration : IEntityTypeConfiguration<CallEvent>
{
    private const string CallId = "CallId";
    private const int KindLength = 20;

    public void Configure(EntityTypeBuilder<CallEvent> builder)
    {
        builder.ToTable("call_events");
        builder.Property(change => change.Id).HasColumnName("id");
        builder.Property<long>(CallId).HasColumnName("call_id");
        builder.Property(change => change.At).HasColumnName("at");
        builder.Property(change => change.Kind).HasColumnName("kind").HasConversion<string>().HasMaxLength(KindLength);
        builder.Property(change => change.Details).HasColumnName("details");
        builder.HasOne(change => change.Call).WithMany(call => call.History).HasForeignKey(CallId).IsRequired();
    }
}
