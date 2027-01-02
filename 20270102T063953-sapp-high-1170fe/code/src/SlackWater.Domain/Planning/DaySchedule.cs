namespace SlackWater.Domain.Planning;

/// <summary>A day plan under construction. It answers quickly where a visit still fits.</summary>
internal sealed class DaySchedule
{
    private readonly DayProblem problem;
    private readonly RuleCells[] rules;
    private readonly int slack;
    private readonly int margin;
    private readonly Placement[] placements;
    private readonly List<int>[] berthQueues;

    // Per version of the rules: the cells where a transit of that version cannot end, and where it cannot start.
    private readonly CellSet[] blockedEntries;
    private readonly CellSet[] blockedExits;

    public DaySchedule(DayProblem problem)
    {
        this.problem = problem;
        rules = problem.Rules;
        slack = problem.Slack;
        margin = slack - 1;
        placements = new Placement[problem.Visits.Length];
        Array.Fill(placements, Placement.None);
        berthQueues = [.. Enumerable.Range(0, problem.BerthCount).Select(_ => new List<int>())];
        blockedEntries = [.. rules.Select(_ => new CellSet(problem.Length))];
        blockedExits = [.. rules.Select(_ => new CellSet(problem.Length))];
    }

    public ReadOnlySpan<Placement> Placements => placements;

    public Placement this[int visit] => placements[visit];

    public void Place(int visit, Placement placement)
    {
        placements[visit] = placement;
        var queue = berthQueues[placement.Berth];
        var position = queue.Count;
        while (position > 0 && placements[queue[position - 1]].Arrival > placement.Arrival)
        {
            position--;
        }

        queue.Insert(position, visit);
        Block(visit);
    }

    public void CopyFrom(DaySchedule other)
    {
        Array.Copy(other.placements, placements, placements.Length);
        for (var berth = 0; berth < berthQueues.Length; berth++)
        {
            berthQueues[berth].Clear();
            berthQueues[berth].AddRange(other.berthQueues[berth]);
        }

        for (var version = 0; version < rules.Length; version++)
        {
            blockedEntries[version].CopyFrom(other.blockedEntries[version]);
            blockedExits[version].CopyFrom(other.blockedExits[version]);
        }
    }

    public void Remove(ReadOnlySpan<int> visits)
    {
        foreach (var visit in visits)
        {
            if (!placements[visit].IsNone)
            {
                berthQueues[placements[visit].Berth].Remove(visit);
                placements[visit] = Placement.None;
            }
        }

        for (var version = 0; version < rules.Length; version++)
        {
            blockedEntries[version].Clear();
            blockedExits[version].Clear();
        }

        for (var visit = 0; visit < placements.Length; visit++)
        {
            if (!placements[visit].IsNone)
            {
                Block(visit);
            }
        }
    }

    public Placement FindEarliest(int visit, Dice? dice = null, double skipChance = 0, int notBefore = 0)
    {
        var subject = problem.Visits[visit];
        var best = Placement.None;
        var limit = int.MaxValue;
        foreach (var option in subject.Options)
        {
            if (dice is not null && dice.Chance(skipChance))
            {
                continue;
            }

            var arrival = FindAt(subject, option, notBefore, Math.Min(option.Last, limit));
            if (arrival >= 0)
            {
                best = new Placement(option.Berth, option.Rules, arrival);
                limit = arrival - 1;
            }
        }

        return best;
    }

    private int FindAt(DayVisit subject, BerthOption option, int notBefore, int limit)
    {
        var turnaround = rules[option.Rules].Turnaround;
        var first = Math.Max(option.First, notBefore);
        foreach (var other in berthQueues[option.Berth])
        {
            if (first > limit)
            {
                return -1;
            }

            var taken = placements[other];
            var gap = Math.Max(turnaround, rules[taken.Rules].Turnaround) + slack;
            var found = FindFree(subject, option, first, Math.Min(limit, taken.Arrival - gap - subject.StayCells));
            if (found >= 0)
            {
                return found;
            }

            first = Math.Max(first, taken.Arrival + problem.Visits[other].StayCells + gap);
        }

        return FindFree(subject, option, first, limit);
    }

    private int FindFree(DayVisit subject, BerthOption option, int first, int last) =>
        option.Arrivals.FirstFree(first, last, blockedEntries[option.Rules], blockedExits[option.Rules], subject.StayCells);

    private void Block(int visit)
    {
        var placement = placements[visit];
        var transit = rules[placement.Rules].Transit;
        var departure = placement.Arrival + problem.Visits[visit].StayCells;
        BlockTransit(placement.Arrival - transit, placement.Arrival);
        BlockTransit(departure, departure + transit);
    }

    private void BlockTransit(int from, int to)
    {
        for (var version = 0; version < rules.Length; version++)
        {
            var transit = rules[version].Transit;
            blockedEntries[version].AddRange(from - margin, to + transit + margin);
            blockedExits[version].AddRange(from - transit - margin, to + margin);
        }
    }
}
