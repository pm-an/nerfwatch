namespace SlackWater.Domain;

/// <summary>All versions of the harbour rules, and the visit times that follow from them.</summary>
public sealed class RuleBook(IEnumerable<HarbourRules> versions)
{
    private readonly HarbourRules[] _versions = [.. versions.OrderBy(rules => rules.ValidFrom)];

    public HarbourRules InForceAt(long moment)
    {
        var inForce = _versions[0];
        foreach (var version in _versions)
        {
            if (version.ValidFrom.UtcTicks > moment)
            {
                break;
            }

            inForce = version;
        }

        return inForce;
    }

    public VisitTimes TimesOf(PlannedStay stay)
    {
        var arrival = stay.Arrival.UtcTicks;
        return VisitTimes.At(arrival, stay.Stay, InForceAt(arrival).Transit);
    }

    public bool IsAffectedBy(Closure closure, PlannedStay stay) =>
        TimesOf(stay).TransitOverlaps(Interval.Between(closure.From, closure.To));
}
