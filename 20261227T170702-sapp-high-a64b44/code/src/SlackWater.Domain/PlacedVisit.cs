namespace SlackWater.Domain;

/// <summary>A visit at a chosen arrival, with the rules that are in force then.</summary>
internal readonly record struct PlacedVisit(Visit Visit, HarbourRules Rules, long Arrival)
{
    public Period Stay => new(Arrival, Arrival + Visit.Stay.Ticks);

    public Period Inbound => new(Arrival - Rules.Transit.Ticks, Arrival);

    public Period Outbound => new(Stay.End, Stay.End + Rules.Transit.Ticks);

    public Period Whole => new(Inbound.Start, Outbound.End);
}
