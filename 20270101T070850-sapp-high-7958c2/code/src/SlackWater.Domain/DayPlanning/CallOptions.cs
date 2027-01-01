namespace SlackWater.Domain.DayPlanning;

/// <summary>Every option of one call, in order of arrival and therefore of cost.</summary>
internal sealed class CallOptions
{
    public readonly DayCall Call;
    public readonly long Requested;
    public readonly Option[] Options;
    public readonly int CostOfLeavingOut;

    /// <summary>What the plan saves at most by giving this call a place.</summary>
    public readonly int LargestGain;

    private readonly int[] _firstFromStep = new int[ArrivalGrid.StepCount + 1];

    public CallOptions(Harbour harbour, DayCall call)
    {
        Call = call;
        Requested = call.Visit.RequestedArrival.UtcTicks;
        CostOfLeavingOut = DayPlanCost.OfLeavingOut(call.Priority);
        Options = Find(harbour, call);
        LargestGain = Options.Length > 0 ? CostOfLeavingOut - Options[0].Cost : 0;
        MarkRuns();
        IndexSteps();
    }

    /// <summary>The index of the first option that arrives at the moment or later.</summary>
    public int FirstFrom(long moment)
    {
        if (moment <= Requested)
        {
            return 0;
        }

        var step = (moment - Requested + ArrivalGrid.StepTicks - 1) / ArrivalGrid.StepTicks;
        return step >= ArrivalGrid.StepCount ? Options.Length : _firstFromStep[step];
    }

    private static Option[] Find(Harbour harbour, DayCall call)
    {
        var options = new List<Option>();
        for (var step = 0; step < ArrivalGrid.StepCount; step++)
        {
            var arrival = ArrivalGrid.ArrivalAt(call.Visit, step);
            int[] berths = [.. harbour.ValidBerths(call.Visit, arrival).Select(harbour.IndexOf)];
            if (berths.Length > 0)
            {
                var rules = harbour.Rules.InForceAt(arrival);
                var cost = DayPlanCost.OfWaiting(call.Priority, step * ArrivalGrid.StepMinutes);
                options.Add(new Option(step, cost, VisitTimes.At(arrival, call.Visit.Stay, rules.Transit), rules, berths));
            }
        }

        return [.. options];
    }

    private void MarkRuns()
    {
        for (var i = Options.Length - 1; i >= 0; i--)
        {
            var continues = i + 1 < Options.Length && Options[i].BelongsWith(Options[i + 1]);
            Options[i].RunEnd = continues ? Options[i + 1].RunEnd : i + 1;
        }
    }

    private void IndexSteps()
    {
        var index = Options.Length;
        for (var step = ArrivalGrid.StepCount; step >= 0; step--)
        {
            if (index > 0 && Options[index - 1].Step >= step)
            {
                index--;
            }

            _firstFromStep[step] = index;
        }
    }
}
