namespace SlackWater.Domain;

internal sealed class RuleBook(IReadOnlyList<HarbourRules> rules)
{
    private readonly HarbourRules[] versions = [.. rules.OrderBy(version => version.ValidFrom)];

    /// <summary>The version valid at the arrival. The first version also covers the time before it.</summary>
    public HarbourRules At(DateTimeOffset arrival) =>
        Array.FindLast(versions, version => version.ValidFrom <= arrival) ?? versions[0];

    public Passage PassageOf(PlannedStay stay) => Passage.Of(At(stay.Arrival), stay.Arrival, stay.Stay);
}
