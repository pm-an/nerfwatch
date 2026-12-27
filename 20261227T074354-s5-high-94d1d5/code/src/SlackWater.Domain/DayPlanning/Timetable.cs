namespace SlackWater.Domain.DayPlanning;

internal readonly record struct Placement(int Berth, int Offset)
{
    public static readonly Placement None = new(-1, -1);

    public bool IsPlanned => Offset >= 0;
}

/// <summary>
/// The fixed stays and the calls planned so far. Answers which offsets the other stays leave free for a call,
/// with the same channel and berth rules as <see cref="VisitPlanner"/>.
/// </summary>
internal sealed class Timetable
{
    private readonly Candidate[] _candidates;
    // Indexed by entry: the candidates come first, then the fixed stays.
    private readonly Occupancy[] _entries;
    private readonly int[] _active;
    private readonly int[] _positions;
    private readonly Placement[] _placements;
    // One offset set per berth for occupation, and a last one for the channel.
    private readonly ulong[] _blocked;
    private readonly int _channelStart;
    private int _activeCount;

    public Timetable(HarbourState state, Candidate[] candidates)
    {
        _candidates = candidates;
        var size = candidates.Length + state.PlannedStays.Count;
        _entries = new Occupancy[size];
        _active = new int[size];
        _positions = new int[size];
        _placements = new Placement[candidates.Length];
        Array.Fill(_placements, Placement.None);
        _channelStart = state.Berths.Count * Offsets.Words;
        _blocked = new ulong[_channelStart + Offsets.Words];
        AddFixed(state);
    }

    /// <summary>How much has been looked at so far: the deterministic stand-in for processor time.</summary>
    public long Work { get; private set; }

    public Placement this[int call] => _placements[call];

    public void Place(int call, Placement placement)
    {
        var candidate = _candidates[call];
        var span = candidate.Spans[0];
        foreach (var other in candidate.Spans)
        {
            if (placement.Offset >= other.First)
            {
                span = other;
            }
        }

        var arrival = candidate.Visit.RequestedArrival.UtcTicks + (placement.Offset * Offsets.Step.Ticks);
        _placements[call] = placement;
        Activate(call, new Occupancy(placement.Berth, arrival, arrival + candidate.Visit.Stay.Ticks, span.Transit, span.Turnaround));
    }

    public void Remove(int call)
    {
        _placements[call] = Placement.None;
        var position = _positions[call];
        var moved = _active[--_activeCount];
        _active[position] = moved;
        _positions[moved] = position;
    }

    /// <summary>Works out what the current stays block for this call, for <see cref="FirstFree"/> to read.</summary>
    public void Block(int call)
    {
        var candidate = _candidates[call];
        var requested = candidate.Visit.RequestedArrival.UtcTicks;
        var stay = candidate.Visit.Stay.Ticks;
        var latest = requested + ((Offsets.Count - 1) * Offsets.Step.Ticks) + stay;
        Array.Clear(_blocked);
        foreach (var span in candidate.Spans)
        {
            var reach = span.Transit + span.Turnaround;
            for (var index = 0; index < _activeCount; index++)
            {
                var other = _entries[_active[index]];
                var margin = reach + other.Transit + other.Turnaround;
                if (other.Departure + margin > requested && other.Arrival - margin < latest)
                {
                    BlockChannel(other, span, requested, stay);
                    BlockBerth(other, span, requested, stay);
                }
            }
        }

        Work += (candidate.Spans.Length * _activeCount) + candidate.Options.Length + 1;
    }

    /// <summary>The first offset at which the option is free for the call last given to <see cref="Block"/>, or -1.</summary>
    public int FirstFree(BerthOption option) =>
        Offsets.FirstFree(option.Open, _blocked, _channelStart, option.Berth * Offsets.Words);

    private void AddFixed(HarbourState state)
    {
        var berths = state.Berths.Select(berth => berth.Code).ToList();
        for (var index = 0; index < state.PlannedStays.Count; index++)
        {
            var stay = state.PlannedStays[index];
            var transit = Candidate.RulesAt(state.Rules, stay.Arrival).Transit.Ticks;
            var arrival = stay.Arrival.UtcTicks;
            // No turnaround of its own: only the added stay has to keep its distance from a fixed one.
            var occupancy = new Occupancy(berths.IndexOf(stay.BerthCode), arrival, arrival + stay.Stay.Ticks, transit, 0);
            Activate(_candidates.Length + index, occupancy);
        }
    }

    private void Activate(int entry, Occupancy occupancy)
    {
        _entries[entry] = occupancy;
        _positions[entry] = _activeCount;
        _active[_activeCount++] = entry;
    }

    private void BlockChannel(in Occupancy other, in RuleSpan span, long requested, long stay)
    {
        var inboundStart = other.Arrival - other.Transit;
        var outboundEnd = other.Departure + other.Transit;
        var own = span.Transit;
        // Inbound against their inbound and outbound, then outbound against both.
        BlockBetween(_channelStart, span, requested, inboundStart, other.Arrival + own);
        BlockBetween(_channelStart, span, requested, other.Departure, outboundEnd + own);
        BlockBetween(_channelStart, span, requested, inboundStart - stay - own, other.Arrival - stay);
        BlockBetween(_channelStart, span, requested, other.Departure - stay - own, outboundEnd - stay);
    }

    private void BlockBerth(in Occupancy other, in RuleSpan span, long requested, long stay)
    {
        if (other.Berth < 0)
        {
            return;
        }

        var gap = Math.Max(span.Turnaround, other.Turnaround);
        BlockBetween(other.Berth * Offsets.Words, span, requested, other.Arrival - stay - gap, other.Departure + gap);
    }

    /// <summary>Blocks the offsets of the span whose arrival lies strictly between the two moments.</summary>
    private void BlockBetween(int set, in RuleSpan span, long requested, long after, long before)
    {
        var step = Offsets.Step.Ticks;
        var from = after - requested;
        var to = before - requested - 1;
        var first = from < 0 ? span.First : Math.Max(span.First, (int)(from / step) + 1);
        var last = to < 0 ? -1 : (int)Math.Min(span.Last, to / step);
        if (first <= last)
        {
            Offsets.Add(_blocked, set, first, last);
        }
    }

    private readonly record struct Occupancy(int Berth, long Arrival, long Departure, long Transit, long Turnaround);
}
