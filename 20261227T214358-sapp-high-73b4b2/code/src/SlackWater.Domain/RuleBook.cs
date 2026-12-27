namespace SlackWater.Domain;

internal sealed class RuleBook
{
    private readonly HarbourRules[] versions;

    public RuleBook(IReadOnlyList<HarbourRules> rules) => versions = [.. rules.OrderBy(version => version.ValidFrom)];

    public IReadOnlyList<HarbourRules> Versions => versions;

    /// <summary>The version valid at an arrival; the first one also covers anything before it starts.</summary>
    public HarbourRules At(DateTimeOffset arrival)
    {
        var index = versions.Length - 1;
        while (index > 0 && versions[index].ValidFrom > arrival)
        {
            index--;
        }

        return versions[index];
    }
}
