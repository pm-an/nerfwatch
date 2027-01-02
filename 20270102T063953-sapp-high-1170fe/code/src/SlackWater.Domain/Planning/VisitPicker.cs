namespace SlackWater.Domain.Planning;

/// <summary>Chooses the visits that the next attempt takes out and places again.</summary>
internal sealed class VisitPicker(DayProblem problem, Dice dice)
{
    private const int MostPlacedVisits = 12;
    private const int First = -1;
    private const double RandomPickChance = 0.2;
    private const double DepartureChance = 0.25;
    private const double LeftOutChance = 0.5;

    private readonly int[] visits = new int[problem.Visits.Length];
    private readonly double[] distances = new double[problem.Visits.Length];

    /// <summary>
    /// Some of the visits that are left out, with either visits that use the channel around one moment
    /// or visits from the whole plan. Valid until the next call.
    /// </summary>
    public Span<int> Pick(DaySchedule schedule)
    {
        var isRandom = dice.Chance(RandomPickChance);
        var moment = PickMoment(schedule);
        var leftOut = 0;
        for (var visit = 0; visit < visits.Length; visit++)
        {
            visits[visit] = visit;
            if (!schedule[visit].IsNone)
            {
                distances[visit] = dice.Fraction() * (isRandom ? 1 : Distance(schedule, visit, moment));
            }
            else if (dice.Chance(LeftOutChance))
            {
                distances[visit] = First;
                leftOut++;
            }
            else
            {
                distances[visit] = double.MaxValue;
            }
        }

        Array.Sort(distances, visits);
        return visits.AsSpan(0, Math.Min(leftOut + 1 + dice.Roll(MostPlacedVisits), visits.Length));
    }

    private int PickMoment(DaySchedule schedule)
    {
        var visit = dice.Roll(visits.Length);
        var arrival = schedule[visit].IsNone ? problem.Visits[visit].Requested : schedule[visit].Arrival;
        return dice.Chance(DepartureChance) ? arrival + problem.Visits[visit].StayCells : arrival;
    }

    private int Distance(DaySchedule schedule, int visit, int moment)
    {
        var fromArrival = schedule[visit].Arrival - moment;
        return Math.Min(Math.Abs(fromArrival), Math.Abs(fromArrival + problem.Visits[visit].StayCells));
    }
}
