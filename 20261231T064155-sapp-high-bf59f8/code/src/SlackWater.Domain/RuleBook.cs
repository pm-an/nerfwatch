namespace SlackWater.Domain;

internal sealed class RuleBook(IReadOnlyList<HarbourRules> rules)
{
    private readonly HarbourRules[] _versions = [.. rules.OrderBy(rule => rule.ValidFrom)];

    /// <summary>The latest version that has started; before the first one starts, the first one.</summary>
    public HarbourRules InForceAt(long ticks)
    {
        var index = _versions.Length - 1;
        while (index > 0 && _versions[index].ValidFrom.UtcTicks > ticks)
        {
            index--;
        }

        return _versions[index];
    }

    public Passage PassageOf(long arrival, TimeSpan stay) => Passage.Of(arrival, stay, InForceAt(arrival).Transit);
}
