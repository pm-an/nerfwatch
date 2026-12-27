namespace SlackWater.Domain.Planning;

internal sealed class RulesBook
{
    private readonly HarbourRules[] versions;

    public RulesBook(IReadOnlyList<HarbourRules> rules) =>
        versions = [.. rules.OrderBy(version => version.ValidFrom)];

    public HarbourRules At(long arrival) => versions[IndexAt(arrival)];

    public int IndexAt(long arrival)
    {
        var index = versions.Length - 1;
        while (index > 0 && versions[index].ValidFrom.UtcTicks > arrival)
        {
            index--;
        }

        return index;
    }
}
