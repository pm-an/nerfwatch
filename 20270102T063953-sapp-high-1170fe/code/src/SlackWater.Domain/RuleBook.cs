namespace SlackWater.Domain;

/// <summary>Finds the version of the harbour rules that is in force.</summary>
public sealed class RuleBook(IEnumerable<HarbourRules> versions)
{
    private readonly HarbourRules[] versions = [.. versions.OrderBy(version => version.ValidFrom)];

    public HarbourRules At(DateTimeOffset arrival) =>
        Array.FindLast(versions, version => version.ValidFrom <= arrival) ?? versions[0];

    public VisitTimes TimesOf(DateTimeOffset arrival, TimeSpan stay) =>
        VisitTimes.Of(arrival, stay, At(arrival).Transit);
}
