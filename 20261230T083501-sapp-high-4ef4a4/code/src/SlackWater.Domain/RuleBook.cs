namespace SlackWater.Domain;

/// <summary>All versions of the harbour rules.</summary>
public sealed class RuleBook
{
    private readonly HarbourRules[] _versions;

    public RuleBook(IEnumerable<HarbourRules> versions)
    {
        _versions = [.. versions.OrderBy(version => version.ValidFrom)];
        if (_versions.Length == 0)
        {
            throw new ArgumentException("A harbour has at least one version of its rules.", nameof(versions));
        }
    }

    /// <summary>True when the ship enters or leaves while the harbour is closed.</summary>
    public bool IsAffectedBy(PlannedStay stay, Closure closure) => MovementOf(stay).TransitOverlaps(Period.Of(closure));

    internal HarbourRules At(long arrival) =>
        Array.FindLast(_versions, version => version.ValidFrom.UtcTicks <= arrival) ?? _versions[0];

    internal Movement MovementOf(PlannedStay stay) =>
        Movement.Of(stay.Arrival.UtcTicks, stay.Stay, At(stay.Arrival.UtcTicks));
}
