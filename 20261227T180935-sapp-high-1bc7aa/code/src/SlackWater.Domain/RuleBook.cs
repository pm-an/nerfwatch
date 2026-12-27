namespace SlackWater.Domain;

/// <summary>Finds the version of the rules in force at an arrival.</summary>
internal sealed class RuleBook(IReadOnlyList<HarbourRules> versions)
{
    private readonly HarbourRules[] _versions = [.. versions.OrderBy(version => version.ValidFrom)];

    public HarbourRules At(DateTimeOffset arrival)
    {
        var inForce = _versions[0];
        foreach (var version in _versions)
        {
            if (version.ValidFrom <= arrival)
            {
                inForce = version;
            }
        }

        return inForce;
    }
}
