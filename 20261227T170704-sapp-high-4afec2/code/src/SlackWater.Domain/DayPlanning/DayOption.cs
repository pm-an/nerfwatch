namespace SlackWater.Domain.DayPlanning;

/// <summary>A call under one version of the rules, with the arrival steps that everything fixed leaves open.</summary>
internal sealed class DayOption(int call, Visit visit, HarbourRules rules, int berths)
{
    private readonly long requested = visit.RequestedArrival.UtcTicks;

    public readonly int Call = call;
    public readonly HarbourRules Rules = rules;
    public readonly long Stay = visit.Stay.Ticks;
    public readonly long Transit = rules.Transit.Ticks;

    /// <summary>The steps open at one berth or another.</summary>
    public readonly BitRow Open = new(ArrivalWindow.Steps);

    public readonly BitRow[] OpenByBerth = [.. Enumerable.Range(0, berths).Select(_ => new BitRow(ArrivalWindow.Steps))];

    public long EntryAt(int step) => ArrivalAt(step) - Transit;

    public long ArrivalAt(int step) => requested + (step * ArrivalWindow.Step.Ticks);

    public long ExitAt(int step) => ArrivalAt(step) + Stay;

    public void Add(int berth, int step)
    {
        Open.Set(step);
        OpenByBerth[berth].Set(step);
    }
}
