namespace SlackWater.Domain;

internal static class RuleVersions
{
    /// <summary>The newest version that started by then. Before the first version starts, that first one counts.</summary>
    public static HarbourRules InForceAt(this IReadOnlyList<HarbourRules> versions, long at)
    {
        var inForce = versions[0];
        for (var i = 1; i < versions.Count; i++)
        {
            if (Replaces(versions[i], inForce, at))
            {
                inForce = versions[i];
            }
        }

        return inForce;
    }

    private static bool Replaces(HarbourRules candidate, HarbourRules current, long at)
    {
        var candidateStarted = candidate.ValidFrom.UtcTicks <= at;
        var currentStarted = current.ValidFrom.UtcTicks <= at;
        return candidateStarted == currentStarted
            ? candidateStarted == candidate.ValidFrom > current.ValidFrom
            : candidateStarted;
    }
}
