namespace SlackWater.Domain;

public static class HarbourRulesExtensions
{
    /// <summary>The version in force at the moment. The oldest version also covers the time before it.</summary>
    public static HarbourRules InForceAt(this IReadOnlyList<HarbourRules> versions, DateTimeOffset at) =>
        versions.Where(version => version.ValidFrom <= at).MaxBy(version => version.ValidFrom)
        ?? versions.OrderBy(version => version.ValidFrom).First();
}
