namespace SlackWater.Domain;

/// <summary>
/// Chooses which stays one round of the search takes out, in one of three ways: any, neighbours in time, or whatever
/// is in the way of a call that is forced in.
/// </summary>
internal sealed class Removal(PlanCall[] calls, Schedule schedule, Random random, int berthCount)
{
    private const int MostRemoved = 9;

    // Out of this many rounds, the first ones take any stays, the next ones neighbours, the rest force a call in.
    private const int Rounds = 11;
    private const int AnyRounds = 1;
    private const int NearRounds = 6;

    private readonly List<int> _pool = [];

    /// <summary>Takes stays out and returns every call that now needs a place.</summary>
    public List<int> TakeOut()
    {
        _pool.Clear();
        var way = random.Next(Rounds);
        if (way < AnyRounds)
        {
            TakeAny(1 + random.Next(MostRemoved));
        }
        else if (way < AnyRounds + NearRounds)
        {
            TakeNear(2 + random.Next(MostRemoved));
        }
        else
        {
            ForceIn();
        }

        for (var call = 0; call < calls.Length; call++)
        {
            if (!schedule[call].IsPlaced && calls[call].CanBePlaced && !_pool.Contains(call))
            {
                _pool.Add(call);
            }
        }

        return _pool;
    }

    private void Take(int call)
    {
        schedule.Remove(call);
        _pool.Add(call);
    }

    private void TakeAny(int count)
    {
        for (var attempt = 0; attempt < count; attempt++)
        {
            var call = random.Next(calls.Length);
            if (schedule[call].IsPlaced)
            {
                Take(call);
            }
        }
    }

    // Stays close together in time compete for the channel, so they are best rearranged together.
    private void TakeNear(int count)
    {
        var centre = calls[random.Next(calls.Length)];
        var moment = centre.Requested + (long)(random.NextDouble() * 24 * TimeSpan.TicksPerHour);
        var placed = new List<(double Distance, int Call)>(calls.Length);
        for (var call = 0; call < calls.Length; call++)
        {
            if (schedule[call].IsPlaced)
            {
                var distance = Math.Abs(schedule[call].Movement.Arrival - moment);
                placed.Add((distance + (random.NextDouble() * 3 * TimeSpan.TicksPerHour), call));
            }
        }

        placed.Sort();
        foreach (var (_, call) in placed.Take(count))
        {
            Take(call);
        }
    }

    // Gives a call that waits long, or has no place, a good slot and moves whatever is in the way.
    private void ForceIn()
    {
        var call = CostlyCall();
        var planCall = calls[call];
        var berth = random.Next(berthCount);
        // Squaring leans the choice towards short waits.
        var share = random.NextDouble();
        var from = (int)(share * share * PlanningGrid.LastStep);
        var step = planCall.NextFit(berth, from) ?? planCall.NextFit(berth, 0);
        if (step is not { } forced)
        {
            return;
        }

        if (schedule[call].IsPlaced)
        {
            schedule.Remove(call);
        }

        schedule.Place(call, forced, berth);
        TakeConflicting(call);
    }

    private void TakeConflicting(int forced)
    {
        var mine = schedule[forced];
        for (var call = 0; call < calls.Length; call++)
        {
            var other = schedule[call];
            if (call == forced || !other.IsPlaced)
            {
                continue;
            }

            var turnaround = Math.Max(mine.Turnaround, other.Turnaround);
            if (mine.Movement.SharesChannelWith(other.Movement)
                || (mine.Berth == other.Berth && mine.Movement.IsTooCloseTo(other.Movement, turnaround)))
            {
                Take(call);
            }
        }
    }

    private int CostlyCall()
    {
        var chosen = random.Next(calls.Length);
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var other = random.Next(calls.Length);
            if (calls[other].CostAt(schedule[other].Step) > calls[chosen].CostAt(schedule[chosen].Step))
            {
                chosen = other;
            }
        }

        return chosen;
    }
}
