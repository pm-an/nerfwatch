namespace SlackWater.Domain;

/// <summary>One visit at one arrival: the rules every berth shares are worked out once, the rest per berth.</summary>
internal sealed class ArrivalCheck(
    Visit visit,
    HarbourRules rules,
    Passage passage,
    Water? water,
    IReadOnlyList<Neighbour> neighbours,
    bool harbourClosed)
{
    private const decimal LengthMargin = 1.1m;

    private readonly bool _channelTooShallow =
        water is not null && visit.Draught > rules.ChannelDepth + water.InTransit - rules.UnderKeelClearance;

    private readonly bool _channelBusy = neighbours.Any(other => passage.SharesChannelWith(other.Passage));

    public bool Allows(Berth berth) =>
        water is not null && !_channelTooShallow && !_channelBusy && !harbourClosed
        && IsLongEnough(berth) && HasPower(berth) && !IsTooShallow(berth, water) && !IsOccupied(berth);

    public IReadOnlyList<string> Violations(Berth berth)
    {
        (bool Broken, string Code)[] rulings =
        [
            (water is null, ViolationCodes.TideUnknown),
            (!IsLongEnough(berth), ViolationCodes.BerthLength),
            (!HasPower(berth), ViolationCodes.BerthPower),
            (_channelTooShallow, ViolationCodes.ChannelDepth),
            (water is not null && IsTooShallow(berth, water), ViolationCodes.BerthDepth),
            (IsOccupied(berth), ViolationCodes.BerthOccupied),
            (_channelBusy, ViolationCodes.ChannelBusy),
            (harbourClosed, ViolationCodes.HarbourClosed),
        ];
        return [.. rulings.Where(ruling => ruling.Broken).Select(ruling => ruling.Code)];
    }

    // The plain comparison comes first so that an absurd length cannot overflow the multiplication.
    private bool IsLongEnough(Berth berth) =>
        visit.VesselLength <= berth.Length && visit.VesselLength * LengthMargin <= berth.Length;

    private bool HasPower(Berth berth) => berth.HasShorePower || !visit.NeedsShorePower;

    private bool IsTooShallow(Berth berth, Water tide) =>
        visit.Draught > berth.Depth + tide.AtBerth - rules.BerthClearance;

    private bool IsOccupied(Berth berth) =>
        neighbours.Any(other => other.BerthCode == berth.Code && passage.IsTooCloseTo(other.Passage));
}
