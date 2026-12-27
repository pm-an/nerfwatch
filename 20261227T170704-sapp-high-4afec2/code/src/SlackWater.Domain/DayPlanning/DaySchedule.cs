using System.Numerics;

namespace SlackWater.Domain.DayPlanning;

/// <summary>Where every call is, and the search for the first place that is left for another.</summary>
internal sealed class DaySchedule
{
    private readonly DayPlanProblem problem;
    private readonly ChannelLane[] lanes;
    private readonly LaidOption[][] optionsByCall;
    private readonly Placement?[] placements;
    private readonly Placement[][] atBerth;
    private readonly int[] countAtBerth;
    private readonly int[] berthFreeFrom;

    public DaySchedule(DayPlanProblem problem)
    {
        this.problem = problem;
        var laid = new ChannelLanes(problem.Options);
        lanes = laid.All;
        var byCall = laid.Options.ToLookup(option => option.Source.Call);
        optionsByCall = [.. Enumerable.Range(0, problem.CallCount).Select(call => byCall[call].ToArray())];
        placements = new Placement?[problem.CallCount];
        atBerth = [.. problem.Berths.Select(_ => new Placement[problem.CallCount])];
        countAtBerth = new int[problem.Berths.Length];
        berthFreeFrom = new int[problem.Berths.Length];
        Cost = Enumerable.Range(0, problem.CallCount).Sum(call => (long)problem.CostLeftOut(call));
    }

    public long Cost { get; private set; }

    /// <summary>Grows with the processor time that was used, but is the same on every machine.</summary>
    public long Work { get; private set; }

    public Placement? this[int call] => placements[call];

    public LaidOption[] OptionsOf(int call) => optionsByCall[call];

    public void CountWork(int amount) => Work += amount;

    public Placement?[] Copy() => [.. placements];

    public void CopyTo(Placement?[] target) => placements.CopyTo(target, 0);

    public void Restore(Placement?[] saved, long cost)
    {
        saved.CopyTo(placements, 0);
        Cost = cost;
    }

    /// <summary>Takes a call out. Its place comes free at the next <see cref="Refresh"/>.</summary>
    public void Remove(int call)
    {
        Cost += problem.CostLeftOut(call) - WaitingCost(placements[call]!);
        placements[call] = null;
    }

    /// <summary>Puts a call in a place that is not checked. The place is taken at the next <see cref="Refresh"/>.</summary>
    public void Put(Placement place)
    {
        var call = place.Option.Source.Call;
        placements[call] = place;
        Cost += WaitingCost(place) - problem.CostLeftOut(call);
    }

    public void Refresh()
    {
        foreach (var lane in lanes)
        {
            lane.Clear();
        }

        Array.Clear(countAtBerth);
        foreach (var place in placements)
        {
            if (place is not null)
            {
                Occupy(place);
            }
        }
    }

    /// <summary>
    /// Puts a call in the first place that is free, if there is one. Of several berths at that time it takes the first one,
    /// counted from a given berth. Places for which <paramref name="passOver"/> says so are left alone.
    /// </summary>
    public void PutFirst(int call, int firstBerth, Func<bool> passOver)
    {
        foreach (var option in optionsByCall[call])
        {
            if (FirstPlace(option, firstBerth, passOver) is { } place)
            {
                Put(place);
                Occupy(place);
                return;
            }
        }
    }

    public static bool AreInConflict(Placement arriving, Placement present) =>
        (arriving.Berth == present.Berth && FreeFrom(arriving.Option, present, arriving.Step) > arriving.Step)
        || arriving.SharesChannelWith(present);

    private long WaitingCost(Placement place) => (long)place.Step * problem.CostPerStep(place.Option.Source.Call);

    private void Occupy(Placement place)
    {
        atBerth[place.Berth][countAtBerth[place.Berth]++] = place;
        foreach (var lane in lanes)
        {
            lane.Block(place.Entry, place.Transit);
            lane.Block(place.Exit, place.Transit);
        }

        Work += 2 * lanes.Length;
    }

    private Placement? FirstPlace(LaidOption option, int firstBerth, Func<bool> passOver)
    {
        Array.Clear(berthFreeFrom);
        for (var start = 0; start < ArrivalWindow.Steps; start += BitRow.WordBits)
        {
            Work += 2;
            var reachable = option.ReachableFrom(start);
            while (reachable != 0 && FirstAtAnyBerth(option, firstBerth, start, reachable) is { } place)
            {
                if (!passOver())
                {
                    return place;
                }

                reachable &= BitsFrom(place.Step + 1 - start);
            }
        }

        return null;
    }

    private Placement? FirstAtAnyBerth(LaidOption option, int firstBerth, int start, ulong reachable)
    {
        var (bestStep, bestBerth) = (int.MaxValue, 0);
        for (var offset = 0; offset < berthFreeFrom.Length; offset++)
        {
            var berth = (firstBerth + offset) % berthFreeFrom.Length;
            var step = FirstAtBerth(option, berth, start, reachable & option.Source.OpenByBerth[berth].Window(start), bestStep);
            if (step < bestStep)
            {
                (bestStep, bestBerth) = (step, berth);
            }
        }

        return bestStep == int.MaxValue ? null : new Placement(option, bestBerth, bestStep);
    }

    /// <summary>The first of the candidate steps at which the berth is free, or the limit when none comes before it.</summary>
    private int FirstAtBerth(LaidOption option, int berth, int start, ulong candidates, int limit)
    {
        while (candidates != 0)
        {
            var step = start + BitOperations.TrailingZeroCount(candidates);
            if (step >= limit)
            {
                break;
            }

            if (step >= berthFreeFrom[berth])
            {
                berthFreeFrom[berth] = FreeFrom(option, berth, step);
                if (berthFreeFrom[berth] == step)
                {
                    return step;
                }
            }

            candidates &= BitsFrom(berthFreeFrom[berth] - start);
        }

        return limit;
    }

    /// <summary>The step itself when the berth is free, or else the first step after every ship that is in the way.</summary>
    private int FreeFrom(LaidOption option, int berth, int step)
    {
        Work++;
        var free = step;
        var present = atBerth[berth];
        for (var index = 0; index < countAtBerth[berth]; index++)
        {
            free = Math.Max(free, FreeFrom(option, present[index], step));
        }

        return free;
    }

    private static int FreeFrom(LaidOption option, Placement present, int step)
    {
        var conflict = option.BerthConflicts[present.Option.Index];
        var distance = step - present.Step;
        return distance >= conflict.First && distance <= conflict.Last ? conflict.Last + present.Step + 1 : step;
    }

    private static ulong BitsFrom(int bit) => bit < BitRow.WordBits ? ulong.MaxValue << bit : 0;
}
