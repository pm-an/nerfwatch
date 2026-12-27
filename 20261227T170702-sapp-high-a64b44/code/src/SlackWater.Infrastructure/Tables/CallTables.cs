using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Storage;
using SlackWater.Domain.Calls;

namespace SlackWater.Infrastructure.Tables;

internal sealed class CallTable : IEntityTypeConfiguration<ShipCall>
{
    private const int LongestStatus = 20;

    public void Configure(EntityTypeBuilder<ShipCall> builder)
    {
        builder.ToTable("ship_calls");
        builder.HasDatabaseId();
        builder.HasIndex(call => call.PublicId).IsUnique();
        builder.Property(call => call.Status).HasConversion<string>().HasMaxLength(LongestStatus);
        builder.HasIndex(call => call.Status);
        builder.Property(call => call.Revision).IsConcurrencyToken();
        builder.Ignore(call => call.Visit);
    }
}

internal sealed class CallEventTable : IEntityTypeConfiguration<CallEvent>
{
    private const string CallId = "CallId";
    private const int LongestKind = 20;

    public void Configure(EntityTypeBuilder<CallEvent> builder)
    {
        builder.ToTable("call_events");
        builder.HasDatabaseId();
        builder.HasOne(entry => entry.Call).WithMany().HasForeignKey(CallId).IsRequired().OnDelete(DeleteBehavior.Restrict);
        builder.Property(entry => entry.Kind).HasConversion<string>().HasMaxLength(LongestKind);
    }
}

internal sealed class OutboxTable : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasDatabaseId();
        builder.Property(message => message.Payload).HasColumnType("jsonb");
    }
}
