using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SlackWater.Domain;

namespace SlackWater.Infrastructure.Configurations;

internal sealed class HarbourRulesConfiguration : IEntityTypeConfiguration<HarbourRules>
{
    public void Configure(EntityTypeBuilder<HarbourRules> builder)
    {
        builder.ToTable("harbour_rules");
        builder.HasKey(rules => rules.ValidFrom);
        builder.Property(rules => rules.ValidFrom).HasColumnName("valid_from");
        builder.Property(rules => rules.ChannelDepth).HasColumnName("channel_depth");
        builder.Property(rules => rules.UnderKeelClearance).HasColumnName("under_keel_clearance");
        builder.Property(rules => rules.BerthClearance).HasColumnName("berth_clearance");
        builder.Property(rules => rules.Turnaround).HasColumnName("turnaround");
        builder.Property(rules => rules.Transit).HasColumnName("transit");
        builder.HasData(new HarbourRules(
            new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero),
            ChannelDepth: 5.0m,
            UnderKeelClearance: 1.0m,
            BerthClearance: 0.3m,
            Turnaround: TimeSpan.FromMinutes(30),
            Transit: TimeSpan.FromMinutes(60)));
    }
}
