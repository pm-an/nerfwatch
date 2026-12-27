namespace SlackWater.Domain.DayPlanning;

/// <summary>What the search may do: for every call the arrivals and berths that the water and the fixed stays allow.</summary>
internal sealed class DayPlanProblem
{
    public DayPlanProblem(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var book = new HarbourRuleBook(state);
        Berths = book.BerthsByPreference;
        Calls = [.. calls.Select(call => new PlannableCall(call, book, Berths)).Where(call => call.Modes.Length > 0)];
        Lanes = new ChannelLanes([.. Calls.SelectMany(call => call.Modes)]);
    }

    public Berth[] Berths { get; }

    /// <summary>The calls that have a place in an otherwise empty plan.</summary>
    public PlannableCall[] Calls { get; }

    public ChannelLanes Lanes { get; }
}
