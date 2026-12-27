using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Application.Storage;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasKey(message => message.Id);
        builder.Property(message => message.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(message => message.MessageId).HasColumnName("message_id");
        builder.Property(message => message.CreatedAt).HasColumnName("created_at");
        builder.Property(message => message.Kind).HasColumnName("kind").HasMaxLength(20);
        builder.Property(message => message.Payload).HasColumnName("payload").HasColumnType("jsonb");
        builder.HasIndex(message => message.MessageId).IsUnique();
    }
}
