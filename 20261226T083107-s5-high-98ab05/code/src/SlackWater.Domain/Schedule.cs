using System.Numerics;

namespace SlackWater.Domain;

internal readonly record struct Placement(
    bool IsPlaced, int Berth, int Step, long Arrival, long Departure, long Transit, long Turnaround);

/// <summary>
/// The calls placed so far. The fixed stays are already accounted for in the allowed steps, so only
/// the rules between added stays are applied here.
/// </summary>
internal sealed class Schedule
{
    private readonly DayProblem _problem;
    private readonly Placement[] _placements;
    private readonly ulong[] _blocked;
    private readonly int _channel;

    public Schedule(DayProblem problem)
    {
        _problem = problem;
        _placements = new Placement[problem.Candidates.Length];
        _channel = problem.Berths.Count * DayGrid.Words;
        _blocked = new ulong[_channel + DayGrid.Words];
        Cost = problem.Candidates.Sum(candidate => candidate.MissedCost);
    }

    public long Cost { get; private set; }

    public Placement this[int call] => _placements[call];

    public void CopyFrom(Schedule other)
    {
        Array.Copy(other._placements, _placements, _placements.Length);
        Cost = other.Cost;
    }

    public void Remove(int call)
    {
        var candidate = _problem.Candidates[call];
        Cost += candidate.MissedCost - ((long)candidate.Call.Priority * _placements[call].Step);
        _placements[call] = default;
    }

    /// <summary>
    /// Places an unplaced call at its earliest free step, if it has one, at the first berth free then.
    /// </summary>
    public void Place(int call)
    {
        var candidate = _problem.Candidates[call];
        if (candidate.Earliest == DayGrid.Steps)
        {
            return;
        }

        Block(candidate);
        var step = EarliestFree(candidate, out var berth);
        if (step == DayGrid.Steps)
        {
            return;
        }

        var span = SpanAt(candidate, step);
        var arrival = candidate.Requested + (step * DayGrid.StepTicks);
        _placements[call] = new Placement(true, berth, step, arrival, arrival + candidate.Stay, span.Transit, span.Turnaround);
        Cost += ((long)candidate.Call.Priority * step) - candidate.MissedCost;
    }

    private static RuleSpan SpanAt(Candidate candidate, int step)
    {
        var index = 0;
        while (candidate.Spans[index].Last < step)
        {
            index++;
        }

        return candidate.Spans[index];
    }

    private void Block(Candidate candidate)
    {
        Array.Clear(_blocked);
        var latestEnd = candidate.Requested + candidate.Stay + (DayGrid.Steps * DayGrid.StepTicks);
        foreach (var span in candidate.Spans)
        {
            var reach = span.Transit + span.Turnaround;
            foreach (var other in _placements)
            {
                var margin = reach + other.Transit + other.Turnaround;
                if (other.IsPlaced && other.Arrival - margin < latestEnd && other.Departure + margin > candidate.Requested)
                {
                    BlockAround(candidate, span, other);
                }
            }
        }
    }

    // Each range is the open interval of arrivals at which two half-open periods would overlap.
    private void BlockAround(Candidate candidate, RuleSpan span, in Placement other)
    {
        var stay = candidate.Stay;
        var gap = Math.Max(span.Turnaround, other.Turnaround);
        var inbound = other.Arrival - other.Transit;
        var outbound = other.Departure + other.Transit;
        BlockBetween(candidate, span, _channel, inbound, other.Arrival + span.Transit);
        BlockBetween(candidate, span, _channel, other.Departure, outbound + span.Transit);
        BlockBetween(candidate, span, _channel, inbound - stay - span.Transit, other.Arrival - stay);
        BlockBetween(candidate, span, _channel, other.Departure - stay - span.Transit, outbound - stay);
        BlockBetween(candidate, span, other.Berth * DayGrid.Words, other.Arrival - stay - gap, other.Departure + gap);
    }

    private void BlockBetween(Candidate candidate, RuleSpan span, int offset, long after, long before)
    {
        var first = StepSet.FloorDivide(after - candidate.Requested, DayGrid.StepTicks) + 1;
        var last = StepSet.FloorDivide(before - candidate.Requested - 1, DayGrid.StepTicks);
        if (first <= span.Last && last >= span.First && first <= last)
        {
            StepSet.Add(_blocked, offset, (int)Math.Max(first, span.First), (int)Math.Min(last, span.Last));
        }
    }

    private int EarliestFree(Candidate candidate, out int chosen)
    {
        var earliest = DayGrid.Steps;
        chosen = -1;
        for (var berth = 0; berth < candidate.Allowed.Length; berth++)
        {
            if (candidate.Allowed[berth] is not { } allowed)
            {
                continue;
            }

            for (var word = candidate.Earliest >> 6; word * 64 < earliest; word++)
            {
                var free = allowed[word] & ~(_blocked[_channel + word] | _blocked[(berth * DayGrid.Words) + word]);
                if (free == 0)
                {
                    continue;
                }

                var step = (word * 64) + BitOperations.TrailingZeroCount(free);
                if (step < earliest)
                {
                    earliest = step;
                    chosen = berth;
                }

                break;
            }
        }

        return earliest;
    }
}
