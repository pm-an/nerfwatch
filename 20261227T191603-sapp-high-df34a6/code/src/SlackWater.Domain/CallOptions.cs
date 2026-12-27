namespace SlackWater.Domain;

/// <summary>
/// Where and when one call can go while no other new stay is placed. An arrival is a number of steps after the
/// requested one. Times are ticks, so that the search compares whole numbers.
/// </summary>
internal sealed class CallOptions
{
    public const int None = -1;

    private CallOptions(DayCall call, int steps)
    {
        Call = call;
        Requested = call.Visit.RequestedArrival.UtcTicks;
        Stay = call.Visit.Stay.Ticks;
        CostOfLeavingOut = DayPlanCost.OfLeavingOut(call);
        CostPerStep = call.Priority * (int)ArrivalSearch.Step.TotalMinutes;
        Berths = new int[steps];
        NextOpen = new int[steps + 1];
        Transit = new long[steps];
        Turnaround = new long[steps];
    }

    public DayCall Call { get; }

    public long Requested { get; }

    public long Stay { get; }

    public int CostOfLeavingOut { get; }

    public int CostPerStep { get; }

    /// <summary>For every step the berths that are allowed, one bit for each.</summary>
    public int[] Berths { get; }

    /// <summary>For every step the first one from there on with an allowed berth, or none.</summary>
    public int[] NextOpen { get; }

    public long[] Transit { get; }

    public long[] Turnaround { get; }

    /// <summary>What the call costs at best, when all other calls make way for it.</summary>
    public int LowestCost => NextOpen[0] == None ? CostOfLeavingOut : NextOpen[0] * CostPerStep;

    public static CallOptions Find(Harbour harbour, DayCall call)
    {
        var arrivals = ArrivalSearch.ArrivalsToTry(call.Visit).ToArray();
        var options = new CallOptions(call, arrivals.Length);
        options.NextOpen[arrivals.Length] = None;
        for (var step = arrivals.Length - 1; step >= 0; step--)
        {
            var check = harbour.Check(call.Visit, arrivals[step]);
            options.Transit[step] = check.Rules.Transit.Ticks;
            options.Turnaround[step] = check.Rules.Turnaround.Ticks;
            for (var berth = 0; berth < harbour.BerthsByPreference.Count; berth++)
            {
                options.Berths[step] |= check.Allows(harbour.BerthsByPreference[berth]) ? 1 << berth : 0;
            }

            options.NextOpen[step] = options.Berths[step] != 0 ? step : options.NextOpen[step + 1];
        }

        return options;
    }
}
