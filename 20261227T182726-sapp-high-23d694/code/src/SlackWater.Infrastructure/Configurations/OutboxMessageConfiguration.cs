using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Outbox;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasIndex(message => message.PublicId).IsUnique();
        builder.Property(message => message.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(message => message.Payload).HasColumnType("jsonb");
    }
}
