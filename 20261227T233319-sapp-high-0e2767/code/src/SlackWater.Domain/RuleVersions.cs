namespace SlackWater.Domain;

public static class RuleVersions
{
    /// <summary>The version valid at the moment. Before the first version starts, the first one applies.</summary>
    public static HarbourRules InForceAt(this IReadOnlyList<HarbourRules> versions, DateTimeOffset at) =>
        versions.Where(version => version.ValidFrom <= at).MaxBy(version => version.ValidFrom)
        ?? versions.MinBy(version => version.ValidFrom)
        ?? throw new ArgumentException("There is always at least one version of the rules.", nameof(versions));
}
