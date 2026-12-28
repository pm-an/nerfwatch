using NUnit.Framework;
using static SlackWater.Domain.Tests.Seed;

namespace SlackWater.Domain.Tests;

public class SuggestTests
{
    private readonly VisitPlanner _planner = new();

    [Test]
    public void A_short_stay_waits_for_the_next_high_water()
    {
        Assert.That(_planner.Suggest(State(), Visit(March(1, 10), stayHours: 3)), Is.EqualTo(new Slot("B", March(1, 16, 45))));
    }

    [Test]
    public void A_stay_that_fits_no_high_water_has_no_slot()
    {
        Assert.That(_planner.Suggest(State(), Visit(March(1, 10), stayHours: 5)), Is.Null);
    }

    [Test]
    public void A_long_stay_takes_the_shortest_berth_that_is_deep_enough()
    {
        Assert.That(_planner.Suggest(State(), Visit(March(1, 8), stayHours: 9)), Is.EqualTo(new Slot("A", March(1, 8))));
    }

    [Test]
    public void The_last_moment_of_the_48_hours_still_counts()
    {
        var closed = State() with { Closures = [new Closure(March(1, 0), March(3, 5), "Dredging")] };

        Assert.That(_planner.Suggest(closed, Visit(March(1, 6), draught: 3m)), Is.EqualTo(new Slot("B", March(3, 6))));
    }

    [Test]
    public void A_request_at_the_end_of_the_calendar_has_no_slot()
    {
        Assert.That(_planner.Suggest(State(), Visit(DateTimeOffset.MaxValue)), Is.Null);
    }
}
