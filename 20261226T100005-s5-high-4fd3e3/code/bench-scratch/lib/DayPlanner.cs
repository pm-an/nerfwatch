namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(calls);
        var factory = new WaitingCallFactory(state);
        var fixedCalls = state.PlannedStays.Select(stay => stay.CallId).ToHashSet();
        WaitingCall[] waiting = [.. calls
            .Where(call => !fixedCalls.Contains(call.Visit.CallId))
            .DistinctBy(call => call.Visit.CallId)
            .Select(factory.Create)
            .OfType<WaitingCall>()];
        if (waiting.Length == 0)
        {
            return [];
        }

        var placements = new PlanSearch(waiting, state.Berths.Count).Run();
        return [.. waiting.Zip(placements).Where(pair => pair.Second.Exists).Select(pair => StayAt(state, pair.First, pair.Second))];
    }

    private static PlannedStay StayAt(HarbourState state, WaitingCall call, Placement placement)
    {
        var berth = state.Berths[call.Groups[placement.Group].Berths[placement.Berth]];
        var arrival = call.Visit.RequestedArrival.AddTicks(placement.Step * ArrivalSteps.Ticks);
        return new PlannedStay(call.Visit.CallId, berth.Code, arrival, call.Visit.Stay);
    }
}
