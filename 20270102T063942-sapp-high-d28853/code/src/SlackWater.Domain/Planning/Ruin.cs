namespace SlackWater.Domain;

/// <summary>Takes related calls out of a plan, so that they can be placed again together.</summary>
internal sealed class Ruin
{
    private const int MostRemoved = 10;

    private readonly Candidate[] candidates;
    private readonly int berthCount;
    private readonly Random random;
    private readonly int[] order;
    private readonly long[] distances;

    public Ruin(Candidate[] candidates, int berthCount, Random random)
    {
        this.candidates = candidates;
        this.berthCount = berthCount;
        this.random = random;
        order = new int[candidates.Length];
        distances = new long[candidates.Length];
    }

    public void Apply(Placement[] plan)
    {
        var count = random.Next(2, MostRemoved + 1);
        switch (random.Next(6))
        {
            case 0:
                Scattered(plan, count);
                break;
            case 1:
                Near(plan, count, berth: -1);
                break;
            case 2:
                Near(plan, count, random.Next(berthCount));
                break;
            case 3:
                Near(plan, count / 2, berth: -1);
                Scattered(plan, 2);
                break;
            default:
                MakeRoom(plan);
                break;
        }
    }

    /// <summary>Puts one costly call at an earlier step and ejects whatever clashes with it there.</summary>
    private void MakeRoom(Placement[] plan)
    {
        var first = random.Next(plan.Length);
        var second = random.Next(plan.Length);
        var index = candidates[first].CostOf(plan[first]) >= candidates[second].CostOf(plan[second]) ? first : second;
        var candidate = candidates[index];
        if (candidate.Berths.Length == 0)
        {
            return;
        }

        var berth = candidate.Berths[random.Next(candidate.Berths.Length)];
        var limit = plan[index].IsPlaced ? plan[index].Step + 1 : ArrivalSteps.Count;
        var step = candidate.NextOpen(berth, random.Next(limit));
        if (step < 0)
        {
            return;
        }

        var forced = new Placement(berth, step);
        var times = candidate.TimesAt(step);
        var turnaround = candidate.SegmentAt(step).Turnaround;
        for (var other = 0; other < plan.Length; other++)
        {
            if (other != index && plan[other].IsPlaced && Clash(times, turnaround, berth, other, plan[other]))
            {
                plan[other] = Placement.None;
            }
        }

        plan[index] = forced;
    }

    private bool Clash(StayTimes times, long turnaround, int berth, int other, Placement placement)
    {
        var theirs = candidates[other].TimesAt(placement.Step);
        var gap = Math.Max(turnaround, candidates[other].SegmentAt(placement.Step).Turnaround);
        return times.TransitOverlaps(theirs) || (berth == placement.Berth && times.CrowdsBerth(theirs, gap));
    }

    private void Scattered(Placement[] plan, int count)
    {
        for (var i = 0; i < count; i++)
        {
            plan[random.Next(plan.Length)] = Placement.None;
        }
    }

    /// <summary>Removes the calls placed closest to the time of a costly one, at one berth or at all.</summary>
    private void Near(Placement[] plan, int count, int berth)
    {
        var first = random.Next(plan.Length);
        var second = random.Next(plan.Length);
        var seed = candidates[first].CostOf(plan[first]) >= candidates[second].CostOf(plan[second]) ? first : second;
        var around = candidates[seed].Arrival(random.Next(plan[seed].Step + 1));

        var found = 0;
        for (var index = 0; index < plan.Length; index++)
        {
            if (plan[index].IsPlaced && (berth < 0 || plan[index].Berth == berth))
            {
                order[found] = index;
                distances[found] = Math.Abs(candidates[index].Arrival(plan[index].Step) - around);
                found++;
            }
        }

        Array.Sort(distances, order, 0, found);
        for (var i = 0; i < Math.Min(count, found); i++)
        {
            plan[order[i]] = Placement.None;
        }

        plan[seed] = Placement.None;
    }
}
