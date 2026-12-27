namespace SlackWater.Domain;

/// <summary>Takes some calls out of a draft, so that putting them back can give another plan.</summary>
internal sealed class DayPlanRuin(DayPlanOptions[] calls, DayPlanDraft draft, Random random)
{
    private const int MostTakenOut = 22;
    private const int MostTakenOutAnywhere = 10;

    private readonly double[] distances = new double[calls.Length];
    private readonly int[] nearest = new int[calls.Length];

    public void TakeSomeOut()
    {
        switch (random.Next(10))
        {
            case < 3:
                TakeOutAround(random.Next(calls.Length));
                break;
            case < 6:
                TakeOutAround(DelayedCall());
                break;
            case 6:
                TakeOutAnywhere();
                break;
            default:
                BringForward(DelayedCall());
                break;
        }
    }

    /// <summary>A call that costs more than it would alone, more likely the more it costs.</summary>
    private int DelayedCall()
    {
        long delay = 0;
        for (var call = 0; call < calls.Length; call++)
        {
            delay += DelayOf(call);
        }

        if (delay == 0)
        {
            return random.Next(calls.Length);
        }

        var chosen = random.NextInt64(delay);
        var index = 0;
        while (chosen >= DelayOf(index))
        {
            chosen -= DelayOf(index);
            index++;
        }

        return index;
    }

    private int DelayOf(int call) => draft.CostOf(call) - calls[call].LowestCost;

    private void TakeOutAround(int center)
    {
        var moment = random.Next(2) == 0 ? draft.ArrivalOf(center) : calls[center].RequestedArrival.UtcTicks;
        for (var call = 0; call < calls.Length; call++)
        {
            nearest[call] = call;
            distances[call] = Math.Abs(draft.ArrivalOf(call) - moment) * (0.3 + random.NextDouble());
        }

        Array.Sort(distances, nearest);
        draft.Remove(center);
        var count = Math.Min(random.Next(2, MostTakenOut + 1), calls.Length);
        for (var index = 0; index < count; index++)
        {
            draft.Remove(nearest[index]);
        }
    }

    private void TakeOutAnywhere()
    {
        for (var count = random.Next(1, MostTakenOutAnywhere); count > 0; count--)
        {
            draft.Remove(random.Next(calls.Length));
        }
    }

    /// <summary>Gives a call a better place than it has, preferably the best, and takes out whatever is in the way.</summary>
    private void BringForward(int call)
    {
        var data = calls[call];
        var better = draft.IsPlaced(call) ? draft.OptionOf(call) : data.Arrivals.Length;
        if (better == 0)
        {
            return;
        }

        draft.Remove(call);
        var chance = random.NextDouble();
        var option = (int)(chance * chance * better);
        var berth = data.Berths[random.Next(data.Berths.Length)];
        while (!data.Fits[option][berth])
        {
            berth = data.Berths[random.Next(data.Berths.Length)];
        }

        draft.MakeRoom(call, option, berth);
        draft.Place(call, option, berth);
    }
}
