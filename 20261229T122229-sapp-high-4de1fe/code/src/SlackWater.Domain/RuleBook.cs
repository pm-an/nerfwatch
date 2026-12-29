namespace SlackWater.Domain;

internal sealed class RuleBook(IReadOnlyList<HarbourRules> versions)
{
    private readonly HarbourRules[] _versions = [.. versions.OrderBy(rules => rules.ValidFrom)];

    /// <summary>The version in force at the moment; before the first one starts, the first.</summary>
    public HarbourRules At(long ticks)
    {
        var current = _versions[0];
        foreach (var version in _versions)
        {
            if (version.ValidFrom.UtcTicks > ticks)
            {
                break;
            }

            current = version;
        }

        return current;
    }
}
