namespace SlackWater.Domain;

public static class RuleBook
{
    /// <summary>The latest version that is valid at the moment; before the first version, the first one.</summary>
    public static HarbourRules InForce(IReadOnlyList<HarbourRules> rules, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(rules);
        HarbourRules? current = null;
        var first = rules[0];
        foreach (var version in rules)
        {
            if (version.ValidFrom <= at && (current is null || version.ValidFrom > current.ValidFrom))
            {
                current = version;
            }

            if (version.ValidFrom < first.ValidFrom)
            {
                first = version;
            }
        }

        return current ?? first;
    }
}
