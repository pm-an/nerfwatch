namespace SlackWater.Domain.Planning;

internal sealed class RulesHistory(IEnumerable<HarbourRules> versions)
{
    private readonly HarbourRules[] versions = [.. versions.OrderBy(version => version.ValidFrom)];

    /// <summary>The version in force. An arrival before the first version gets that first version.</summary>
    public HarbourRules At(long arrival) =>
        Array.FindLast(versions, version => version.ValidFrom.UtcTicks <= arrival) ?? versions[0];

    /// <summary>The times of a planned stay, whose transits follow the rules valid at its own arrival.</summary>
    public VisitTimes TimesOf(PlannedStay stay) =>
        VisitTimes.Of(stay.Arrival.UtcTicks, stay.Stay, At(stay.Arrival.UtcTicks).Transit);
}
