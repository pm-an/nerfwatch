namespace SlackWater.Domain;

/// <summary>
/// One call with every arrival that the fixed harbour allows. What is left to check during the search
/// is only how the added stays get along with each other.
/// </summary>
internal sealed class Candidate
{
    public const int NoStep = int.MaxValue;

    public required DayCall Call { get; init; }

    public required long Requested { get; init; }

    public required long Stay { get; init; }

    /// <summary>Indexes of the berths that allow at least one arrival.</summary>
    public required int[] Berths { get; init; }

    /// <summary>Per berth and step, the first allowed step at or after it.</summary>
    public required int[][] NextAllowed { get; init; }

    public required long[] Transit { get; init; }

    public required long[] Turnaround { get; init; }

    public static Candidate From(Harbour harbour, IReadOnlyList<Berth> berths, DayCall call)
    {
        var requested = call.Visit.RequestedArrival.UtcTicks;
        var surroundings = harbour.Around(call.Visit, requested, requested + ArrivalGrid.Horizon.Ticks);
        var next = new int[berths.Count][];
        for (var berth = 0; berth < berths.Count; berth++)
        {
            next[berth] = new int[ArrivalGrid.LastStep + 2];
            next[berth][^1] = NoStep;
        }

        var transit = new long[ArrivalGrid.LastStep + 1];
        var turnaround = new long[ArrivalGrid.LastStep + 1];
        for (var step = ArrivalGrid.LastStep; step >= 0; step--)
        {
            var assessment = surroundings.At(requested + (step * ArrivalGrid.StepTicks));
            transit[step] = assessment.Rules.Transit.Ticks;
            turnaround[step] = assessment.Rules.Turnaround.Ticks;
            for (var berth = 0; berth < berths.Count; berth++)
            {
                var allowed = assessment.AnyBerth == Violations.None && assessment.At(berths[berth]) == Violations.None;
                next[berth][step] = allowed ? step : next[berth][step + 1];
            }
        }

        return new Candidate
        {
            Call = call,
            Requested = requested,
            Stay = call.Visit.Stay.Ticks,
            Berths = [.. Enumerable.Range(0, berths.Count).Where(berth => next[berth][0] != NoStep)],
            NextAllowed = next,
            Transit = transit,
            Turnaround = turnaround,
        };
    }
}
