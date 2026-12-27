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
    }
}
