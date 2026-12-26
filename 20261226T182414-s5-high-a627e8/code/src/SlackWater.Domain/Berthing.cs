namespace SlackWater.Domain;

/// <summary>
/// One berth and arrival a waiting ship could take. Times are ticks in fields, because the search
/// reads them millions of times and a Debug build does not inline property calls.
/// </summary>
internal sealed class Berthing(int ship, int berth, PlannedStay stay, HarbourRules rules, long cost)
{
    public readonly int Ship = ship;
    public readonly int Berth = berth;
    public readonly PlannedStay Stay = stay;
    public readonly long InboundFrom = (stay.Arrival - rules.Transit).UtcTicks;
    public readonly long Arrival = stay.Arrival.UtcTicks;
    public readonly long Departure = (stay.Arrival + stay.Stay).UtcTicks;
    public readonly long OutboundTo = (stay.Arrival + stay.Stay + rules.Transit).UtcTicks;
    public readonly long Turnaround = rules.Turnaround.Ticks;
    public readonly long Cost = cost;
}
