namespace SlackWater.Domain;

/// <summary>A harbour state indexed for checking many plans against it.</summary>
internal sealed class HarbourModel
{
    private const decimal LengthFactor = 1.1m;

    private readonly TideTable _tides;
    private readonly Interval[] _closures;
    private readonly (PlannedStay Stay, VisitTimes Times)[] _stays;
    private readonly Berth[] _berths;

    public HarbourModel(HarbourState state)
    {
        Rules = new RuleBook(state.Rules);
        _tides = new TideTable(state.Tides);
        _closures = [.. state.Closures.Select(closure => new Interval(closure.From.UtcTicks, closure.To.UtcTicks))];
        _stays = [.. state.PlannedStays.Select(stay => (stay, Rules.Times(stay.Arrival.UtcTicks, stay.Stay)))];
        _berths = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
    }

    public RuleBook Rules { get; }

    /// <summary>Shortest first, then by code: the order of preference.</summary>
    public IReadOnlyList<Berth> Berths => _berths;

    public Berth Berth(string code) =>
        Array.Find(_berths, berth => berth.Code == code) ?? throw new ArgumentException($"Unknown berth '{code}'.", nameof(code));

    /// <summary>Lazy, with the cheap rules first, so that asking whether any rule breaks stops early.</summary>
    public IEnumerable<string> Violations(Visit visit, Berth berth, long arrival)
    {
        // Comparing the lengths first keeps the multiplication from overflowing on absurd input.
        if (visit.VesselLength > berth.Length || visit.VesselLength * LengthFactor > berth.Length)
        {
            yield return ViolationCodes.BerthLength;
        }

        if (visit.NeedsShorePower && !berth.HasShorePower)
        {
            yield return ViolationCodes.BerthPower;
        }

        var times = Rules.Times(arrival, visit.Stay);
        if (IsOccupied(visit.CallId, berth.Code, times))
        {
            yield return ViolationCodes.BerthOccupied;
        }

        if (IsChannelBusy(visit.CallId, times))
        {
            yield return ViolationCodes.ChannelBusy;
        }

        if (Array.Exists(_closures, times.TransitsOverlap))
        {
            yield return ViolationCodes.HarbourClosed;
        }

        if (!_tides.Covers(times.Whole))
        {
            yield return ViolationCodes.TideUnknown;
            yield break;
        }

        var rules = Rules.At(arrival);

        // The draught stays on one side of each comparison so that no sum can overflow.
        var channelLimit = rules.ChannelDepth - rules.UnderKeelClearance;
        if (visit.Draught > channelLimit + Math.Min(_tides.Lowest(times.Inbound), _tides.Lowest(times.Outbound)))
        {
            yield return ViolationCodes.ChannelDepth;
        }

        if (visit.Draught > berth.Depth - rules.BerthClearance + _tides.Lowest(times.Stay))
        {
            yield return ViolationCodes.BerthDepth;
        }
    }

    private bool IsOccupied(Guid callId, string berthCode, VisitTimes times)
    {
        var needed = new Interval(times.Arrival - times.Turnaround, times.Departure + times.Turnaround);
        return Array.Exists(_stays, other =>
            other.Stay.CallId != callId && other.Stay.BerthCode == berthCode && needed.Overlaps(other.Times.Stay));
    }

    private bool IsChannelBusy(Guid callId, VisitTimes times) =>
        Array.Exists(_stays, other =>
            other.Stay.CallId != callId
            && (times.TransitsOverlap(other.Times.Inbound) || times.TransitsOverlap(other.Times.Outbound)));
}
