namespace SlackWater.Domain;

public sealed class DayPlanner : IDayPlanner
{
    public IReadOnlyList<PlannedStay> Plan(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var harbour = new Harbour(state);
        DayJob[] jobs = [.. calls.Select(call => DayJob.For(harbour, call)).Where(job => job.HasSlot)];
        if (jobs.Length == 0)
        {
            return [];
        }

        var schedule = new PlanSearch(jobs, harbour.Berths.Count).Run();
        return
        [
            .. jobs.Select((job, index) => (job, index))
                .Where(entry => schedule.Berth[entry.index] >= 0)
                .Select(entry => new PlannedStay(
                    entry.job.Call.Visit.CallId,
                    harbour.Berths[schedule.Berth[entry.index]].Code,
                    new DateTimeOffset(entry.job.ArrivalAt(schedule.Step[entry.index]), TimeSpan.Zero),
                    entry.job.Call.Visit.Stay))
                .OrderBy(stay => stay.Arrival),
        ];
    }
}
