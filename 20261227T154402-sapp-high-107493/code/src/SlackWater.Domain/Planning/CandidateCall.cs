using System.Numerics;

namespace SlackWater.Domain.Planning;

/// <summary>Consecutive grid steps of one call that fall under the same harbour rules.</summary>
internal sealed record RulesSegment(int First, int Last, long Transit, long Turnaround);

/// <summary>A call of a day plan with every slot the fixed harbour allows it.</summary>
internal sealed class CandidateCall
{
    public const int Words = (ArrivalGrid.Count + 63) / 64;

    public CandidateCall(Harbour harbour, DayCall call)
    {
        Visit = call.Visit;
        Priority = call.Priority;
        Requested = call.Visit.RequestedArrival.UtcTicks;
        Stay = call.Visit.Stay.Ticks;
        Segments = SegmentsOf(harbour.Rules, Requested);
        Open = [.. harbour.Berths.Select(berth => OpenSteps(harbour, berth))];
    }

    public Visit Visit { get; }

    public int Priority { get; }

    public long Requested { get; }

    public long Stay { get; }

    public RulesSegment[] Segments { get; }

    /// <summary>Per berth a bit for every step that is valid without other added stays, or null for none.</summary>
    public ulong[]?[] Open { get; }

    public bool CanBePlaced => Array.Exists(Open, steps => steps is not null);

    /// <summary>The first step any berth allows: no plan lets this call wait less.</summary>
    public int EarliestStep => Open.OfType<ulong[]>().Min(FirstSet);

    private static int FirstSet(ulong[] steps)
    {
        var word = Array.FindIndex(steps, bits => bits != 0);
        return (word * 64) + BitOperations.TrailingZeroCount(steps[word]);
    }

    private ulong[]? OpenSteps(Harbour harbour, Berth berth)
    {
        if (!Harbour.Fits(berth, Visit))
        {
            return null;
        }

        var open = new ulong[Words];
        var any = false;
        for (var step = 0; step < ArrivalGrid.Count; step++)
        {
            if (harbour.Check(Visit, berth, Requested + (step * ArrivalGrid.StepTicks)).Count == 0)
            {
                open[step / 64] |= 1UL << (step % 64);
                any = true;
            }
        }

        return any ? open : null;
    }

    private static RulesSegment[] SegmentsOf(RulesBook rules, long requested)
    {
        var segments = new List<RulesSegment>();
        var first = 0;
        for (var step = 1; step <= ArrivalGrid.Count; step++)
        {
            var version = rules.IndexAt(requested + (first * ArrivalGrid.StepTicks));
            if (step == ArrivalGrid.Count || rules.IndexAt(requested + (step * ArrivalGrid.StepTicks)) != version)
            {
                var inForce = rules.At(requested + (first * ArrivalGrid.StepTicks));
                segments.Add(new RulesSegment(first, step - 1, inForce.Transit.Ticks, inForce.Turnaround.Ticks));
                first = step;
            }
        }

        return [.. segments];
    }
}
