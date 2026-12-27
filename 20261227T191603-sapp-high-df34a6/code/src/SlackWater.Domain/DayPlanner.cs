namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var harbour = new Harbour(state);
        var options = calls
            .Select(call => CallOptions.Find(harbour, call))
            .Where(call => call.NextOpen[0] != CallOptions.None)
            .ToArray();
        if (options.Length == 0)
        {
            return [];
        }

        var plan = new DayPlanSearch(options, harbour.BerthsByPreference.Count).Run();
        return
        [
            .. options.Select((option, call) => (option.Call.Visit, Call: call))
                .Where(placed => plan.StepOf(placed.Call) != CallOptions.None)
                .Select(placed => new PlannedStay(
                    placed.Visit.CallId,
                    harbour.BerthsByPreference[plan.BerthOf(placed.Call)].Code,
                    new DateTimeOffset(plan.ArrivalOf(placed.Call), TimeSpan.Zero),
                    placed.Visit.Stay)),
        ];
    }
}
