namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var harbour = new Harbour(state);
        Berth[] berths = [.. state.Berths.OrderBy(berth => berth.Length).ThenBy(berth => berth.Code, StringComparer.Ordinal)];
        CallOptions[] options = [.. calls.Select(call => new CallOptions(harbour, berths, call)).Where(call => call.HasOptions)];
        if (options.Length == 0)
        {
            return [];
        }

        var widestTurnaround = state.Rules.Max(rules => rules.Turnaround.Ticks);
        var best = new PlanSearch(options, () => new Schedule(options, berths.Length, widestTurnaround), berths.Length).Run();
        return [.. options.SelectMany((call, index) => best.PlaceOf(index) is { } place
            ? [new PlannedStay(
                call.Call.Visit.CallId,
                berths[place.Berth].Code,
                call.Call.Visit.RequestedArrival + (place.Step * ArrivalSteps.Length),
                call.Call.Visit.Stay)]
            : Array.Empty<PlannedStay>())];
    }
}
