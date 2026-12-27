namespace SlackWater.Domain;

/// <summary>
/// Where and when one call fits when only the fixed stays are in the harbour. Times are minutes since the origin of
/// the day plan. Moments within a minute are rounded outwards, so a plan without overlaps here has none in reality.
/// </summary>
internal sealed record CallOptions(DayCall Call)
{
    public const int StepMinutes = 5;
    public const int StepCount = (48 * 60 / StepMinutes) + 1;
    private const int LeftOutMinutes = 4_320;

    /// <summary>Per berth and step, the first step from there on that fits, or <see cref="StepCount"/>.</summary>
    public required int[][] NextOnBerth { get; init; }

    /// <summary>As <see cref="NextOnBerth"/>, for the berth that fits first.</summary>
    public required int[] Next { get; init; }

    public required int[] Transit { get; init; }

    public required int[] Turnaround { get; init; }

    public required int Arrival { get; init; }

    public required int ArrivalRoundedUp { get; init; }

    public required int Departure { get; init; }

    public required int DepartureRoundedUp { get; init; }

    public int Priority { get; } = Call.Priority;

    public bool CanBePlanned => Next[0] < StepCount;

    public long Cost(int step) => (long)Priority * (step < StepCount ? step * StepMinutes : LeftOutMinutes);

    public PlannedStay ToStay(string berthCode, int step) =>
        new(Call.Visit.CallId, berthCode, ArrivalAt(Call.Visit, step), Call.Visit.Stay);

    public static DateTimeOffset ArrivalAt(Visit visit, int step) =>
        visit.RequestedArrival + TimeSpan.FromMinutes(step * StepMinutes);
}
