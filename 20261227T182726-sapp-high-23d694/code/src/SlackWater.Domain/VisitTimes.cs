namespace SlackWater.Domain;

/// <summary>When a ship uses the channel and its berth, under the rules valid at its arrival.</summary>
internal sealed record VisitTimes(HarbourRules Rules, Period Inbound, Period Alongside, Period Outbound)
{
    public Period Whole => new(Inbound.Start, Outbound.End);

    public bool MovesDuring(Period period) => Inbound.Overlaps(period) || Outbound.Overlaps(period);

    public bool SharesChannelWith(VisitTimes other) => MovesDuring(other.Inbound) || MovesDuring(other.Outbound);

    public bool CrowdsBerthOf(VisitTimes other) => Alongside.Widen(Rules.Turnaround.Ticks).Overlaps(other.Alongside);
}
