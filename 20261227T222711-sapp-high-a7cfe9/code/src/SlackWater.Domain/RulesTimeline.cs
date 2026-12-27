namespace SlackWater.Domain;

/// <summary>The versions of the harbour rules, each in force from its start date.</summary>
internal sealed class RulesTimeline(IReadOnlyList<HarbourRules> versions)
{
    private readonly HarbourRules[] _versions = [.. versions.OrderBy(rules => rules.ValidFrom)];

    /// <summary>The version in force at the moment; the first one for anything before it.</summary>
    public HarbourRules At(long moment)
    {
        var index = _versions.Length - 1;
        while (index > 0 && _versions[index].ValidFrom.UtcTicks > moment)
        {
            index--;
        }

        return _versions[index];
    }

    public Occupation Occupy(PlannedStay stay) => Occupation.Of(stay, At(stay.Arrival.UtcTicks));
}
