namespace SlackWater.Domain.DayPlanning;

/// <summary>One step of the search: takes some calls out of the schedule and puts them back in another order.</summary>
internal sealed class Reshuffle(CallOptions[] calls, Schedule schedule, SearchRandom random)
{
    private const int MostToTakeOut = 10;
    private const int TriesForDelayedCall = 5;
    private const int OneInLeftOutTried = 3;
    private const double ChanceOfLeavingOut = 0.02;
    private const double ChanceOfOtherBerth = 0.25;
    private const double ChanceOfLaterStart = 0.05;
    private const int MostStepsMoved = 12;
    private const double PrioritySpread = 3;

    private readonly TakenOut _out = new(schedule, calls.Length);

    /// <summary>Changes the schedule and returns true, or leaves it as it was when it would cost more than the limit.</summary>
    public bool TryWithin(double costLimit)
    {
        _out.Clear();
        TakeSomeOut();
        TakeSomeLeftOut();
        ChooseOrder();
        if (PutBackWithin(costLimit))
        {
            return true;
        }

        _out.Undo();
        return false;
    }

    private void TakeSomeOut()
    {
        var wanted = 1 + random.Below(MostToTakeOut);
        switch (random.Fraction())
        {
            case < 0.25:
                MoveForward(DelayedCall());
                break;
            case < 0.35:
                TakeOutAny(wanted);
                break;
            case < 0.84:
                TakeOutWithBlockers(DelayedCall(), wanted);
                break;
            default:
                TakeOutNeighbours(wanted);
                break;
        }
    }

    private int DelayedCall()
    {
        var call = random.Below(calls.Length);
        for (var tries = 1; tries < TriesForDelayedCall && schedule.PlacementOf(call) is { Option.Step: 0 }; tries++)
        {
            call = random.Below(calls.Length);
        }

        return call;
    }

    /// <summary>Gives the call an earlier option and takes out every call that is in its way there.</summary>
    private void MoveForward(int call)
    {
        var options = calls[call].Options;
        var earlierCount = schedule.PlacementOf(call) is { } current ? calls[call].FirstFrom(current.Option.Arrival) : options.Length;
        _out.Add(call);
        if (earlierCount == 0)
        {
            return;
        }

        var option = options[random.Below(earlierCount)];
        var berth = option.Berths[random.Below(option.Berths.Length)];
        for (var other = 0; other < calls.Length; other++)
        {
            if (schedule.PlacementOf(other) is { } placement
                && (option.SharesChannelWith(placement.Option) || (berth == placement.Berth && option.SharesBerthTimeWith(placement.Option))))
            {
                _out.Add(other);
            }
        }

        var from = calls[call].FirstFrom(option.Arrival - (random.Below(MostStepsMoved) * ArrivalGrid.StepTicks));
        if (schedule.FirstFree(call, from, 0, double.MaxValue) is { } moved)
        {
            schedule.Place(call, moved);
        }
    }

    private void TakeOutAny(int wanted)
    {
        for (var i = 0; i < wanted; i++)
        {
            _out.Add(random.Below(calls.Length));
        }
    }

    /// <summary>The call itself and some that use the channel between its requested arrival and its departure.</summary>
    private void TakeOutWithBlockers(int call, int wanted)
    {
        var requested = calls[call].Requested;
        var end = schedule.PlacementOf(call)?.Option.ExitEnd ?? ArrivalGrid.LastArrival(requested);
        _out.Add(call);
        for (var i = 0; i < wanted; i++)
        {
            var first = schedule.Channel.FirstEndingAfter(requested);
            var count = schedule.Channel.FirstEndingAfter(end) - first;
            if (count == 0)
            {
                return;
            }

            _out.Add(schedule.Channel.CallAt(first + random.Below(count)));
        }
    }

    /// <summary>Calls that use the channel one after another.</summary>
    private void TakeOutNeighbours(int wanted)
    {
        var index = random.Below(schedule.Channel.Count + 1);
        for (var i = 0; i < wanted && index < schedule.Channel.Count; i++)
        {
            _out.Add(schedule.Channel.CallAt(index));
            index = Math.Max(0, index - random.Below(2));
        }
    }

    private void TakeSomeLeftOut()
    {
        for (var call = 0; call < calls.Length; call++)
        {
            if (schedule.PlacementOf(call) is null && random.Below(OneInLeftOutTried) == 0)
            {
                _out.Add(call);
            }
        }
    }

    private void ChooseOrder()
    {
        if (random.Below(2) == 0)
        {
            _out.SortBy(_ => random.Fraction());
        }
        else
        {
            _out.SortBy(call => (PrioritySpread * random.Fraction()) - calls[call].Call.Priority);
        }
    }

    private bool PutBackWithin(double costLimit)
    {
        var possibleGain = 0;
        for (var i = 0; i < _out.Count; i++)
        {
            possibleGain += PossibleGain(_out[i]);
        }

        for (var i = 0; i < _out.Count && schedule.Cost - possibleGain <= costLimit; i++)
        {
            var call = _out[i];
            possibleGain -= PossibleGain(call);
            if (schedule.PlacementOf(call) is null && random.Fraction() > ChanceOfLeavingOut)
            {
                PutBack(call, costLimit - (schedule.Cost - calls[call].CostOfLeavingOut - possibleGain));
            }
        }

        return schedule.Cost - possibleGain <= costLimit;
    }

    private int PossibleGain(int call) => schedule.PlacementOf(call) is null ? calls[call].LargestGain : 0;

    private void PutBack(int call, double costLimit)
    {
        var berthOffset = random.Fraction() < ChanceOfOtherBerth ? random.Below(schedule.BerthCount) : 0;
        var placement = schedule.FirstFree(call, 0, berthOffset, costLimit);
        if (placement is not null && random.Fraction() < ChanceOfLaterStart)
        {
            var later = placement.Option.Arrival + ((1 + random.Below(MostStepsMoved)) * ArrivalGrid.StepTicks);
            placement = schedule.FirstFree(call, calls[call].FirstFrom(later), berthOffset, costLimit) ?? placement;
        }

        if (placement is not null)
        {
            schedule.Place(call, placement);
        }
    }
}
