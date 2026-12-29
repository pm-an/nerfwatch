namespace SlackWater.Domain;

public static class RuleVersions
{
    /// <summary>The latest version valid at the moment, or the earliest one before any is.</summary>
    public static HarbourRules InForce(IReadOnlyList<HarbourRules> rules, long utcTicks) =>
        rules.Where(version => version.ValidFrom.UtcTicks <= utcTicks).MaxBy(version => version.ValidFrom)
        ?? rules.MinBy(version => version.ValidFrom)
        ?? throw new InvalidOperationException("A harbour has at least one version of its rules.");
}
