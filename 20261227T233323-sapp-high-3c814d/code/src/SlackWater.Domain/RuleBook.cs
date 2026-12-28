namespace SlackWater.Domain;

internal sealed class RuleBook(IReadOnlyList<HarbourRules> versions)
{
    private readonly HarbourRules[] _versions = [.. versions.OrderBy(rules => rules.ValidFrom)];

    public HarbourRules At(long ticks)
    {
        var index = _versions.Length - 1;
        while (index > 0 && _versions[index].ValidFrom.UtcTicks > ticks)
        {
            index--;
        }

        return _versions[index];
    }

    public VisitTimes Times(long arrival, TimeSpan stay)
    {
        var rules = At(arrival);
        return new VisitTimes(arrival, arrival + stay.Ticks, rules.Transit.Ticks, rules.Turnaround.Ticks);
    }
}
