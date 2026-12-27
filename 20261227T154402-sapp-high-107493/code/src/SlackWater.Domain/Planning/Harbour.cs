namespace SlackWater.Domain.Planning;

/// <summary>A harbour state prepared for checking many candidate plans.</summary>
internal sealed class Harbour
{
    private const decimal BerthLengthPerVesselLength = 1.1m;

    private readonly TideCurve tides;
    private readonly Period[] closures;
    private readonly OtherStay[] stays;

    public Harbour(HarbourState state)
    {
        Rules = new RulesBook(state.Rules);
        Berths = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
        tides = new TideCurve(state.Tides);
        closures = [.. state.Closures.Select(closure => new Period(closure.From.UtcTicks, closure.To.UtcTicks))];
        stays = [.. state.PlannedStays.Select(stay => new OtherStay(stay.CallId, stay.BerthCode, MovementOf(stay)))];
    }

    public RulesBook Rules { get; }

    /// <summary>In order of preference: shortest first, then lowest code.</summary>
    public IReadOnlyList<Berth> Berths { get; }

    public static bool Fits(Berth berth, Visit visit) => !IsTooShort(berth, visit) && !LacksPower(berth, visit);

    public Berth BerthWithCode(string code) =>
        Berths.FirstOrDefault(berth => berth.Code == code)
        ?? throw new ArgumentException($"There is no berth {code}.", nameof(code));

    public List<string> Check(Visit visit, Berth berth, long arrival)
    {
        var rules = Rules.At(arrival);
        var movement = Movement.Of(arrival, visit.Stay.Ticks, rules.Transit.Ticks);
        var covered = tides.Covers(movement.Inbound.Start, movement.Outbound.End);
        var broken = new List<string>();
        Require(broken, covered, ViolationCodes.TideUnknown);
        Require(broken, !IsTooShort(berth, visit), ViolationCodes.BerthLength);
        Require(broken, !LacksPower(berth, visit), ViolationCodes.BerthPower);
        if (covered)
        {
            var channel = Math.Min(tides.Lowest(movement.Inbound), tides.Lowest(movement.Outbound));
            Require(broken, rules.ChannelDepth + channel - rules.UnderKeelClearance >= visit.Draught, ViolationCodes.ChannelDepth);
            var alongside = tides.Lowest(movement.Berthed);
            Require(broken, berth.Depth + alongside - rules.BerthClearance >= visit.Draught, ViolationCodes.BerthDepth);
        }

        CheckOtherStays(broken, visit.CallId, berth.Code, movement, rules.Turnaround.Ticks);
        Require(broken, !Array.Exists(closures, movement.TransitOverlaps), ViolationCodes.HarbourClosed);
        return broken;
    }

    private void CheckOtherStays(List<string> broken, Guid callId, string berthCode, Movement movement, long turnaround)
    {
        var occupied = false;
        var busy = false;
        foreach (var other in stays)
        {
            if (other.CallId == callId)
            {
                continue;
            }

            var reserved = new Period(other.Movement.Berthed.Start - turnaround, other.Movement.Berthed.End + turnaround);
            occupied |= other.BerthCode == berthCode && movement.Berthed.Overlaps(reserved);
            busy |= movement.TransitOverlaps(other.Movement.Inbound) || movement.TransitOverlaps(other.Movement.Outbound);
        }

        Require(broken, !occupied, ViolationCodes.BerthOccupied);
        Require(broken, !busy, ViolationCodes.ChannelBusy);
    }

    private Movement MovementOf(PlannedStay stay) =>
        Movement.Of(stay.Arrival.UtcTicks, stay.Stay.Ticks, Rules.At(stay.Arrival.UtcTicks).Transit.Ticks);

    private static bool IsTooShort(Berth berth, Visit visit) =>
        visit.VesselLength > berth.Length / BerthLengthPerVesselLength;

    private static bool LacksPower(Berth berth, Visit visit) => visit.NeedsShorePower && !berth.HasShorePower;

    private static void Require(List<string> broken, bool holds, string code)
    {
        if (!holds)
        {
            broken.Add(code);
        }
    }

    private readonly record struct OtherStay(Guid CallId, string BerthCode, Movement Movement);
}
