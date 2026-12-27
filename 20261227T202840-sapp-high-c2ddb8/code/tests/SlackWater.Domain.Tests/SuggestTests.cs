using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

internal sealed class SuggestTests
{
    private readonly VisitPlanner planner = new();

    [TestCase("2027-03-01 10:00", 3, "2027-03-01 16:45", "B")]
    [TestCase("2027-03-01 08:00", 9, "2027-03-01 08:00", "A")]
    public void The_first_arrival_with_a_valid_berth_wins(string requested, double hours, string arrival, string berth) =>
        Assert.That(
            planner.Suggest(State, Ship(requested, hours, draught: 6.4m)),
            Is.EqualTo(new Slot(berth, At(arrival))));

    [Test]
    public void A_stay_too_long_for_one_high_water_and_too_short_for_two_has_no_slot() =>
        Assert.That(planner.Suggest(State, Ship("2027-03-01 10:00", 5, draught: 6.4m)), Is.Null);

    [Test]
    public void Of_equally_long_berths_the_lowest_code_wins()
    {
        var state = State with { Berths = [new("E", 100m, 9m, true), new("D", 100m, 9m, true), new("C", 180m, 9m, true)] };

        Assert.That(planner.Suggest(state, Ship())?.BerthCode, Is.EqualTo("D"));
    }

    [TestCase("2027-03-03 08:00", "2027-03-03 08:00", Description = "After exactly 48 hours")]
    [TestCase("2027-03-03 08:01", null, Description = "One minute later")]
    public void The_search_ends_after_48_hours(string opens, string? arrival)
    {
        var opensForTransit = At(opens) - Rules.Transit;
        var state = State with { Closures = [new Closure(At("2027-03-01 00:00"), opensForTransit, "Storm")] };

        Assert.That(planner.Suggest(state, Ship())?.Arrival, Is.EqualTo(arrival is null ? null : At(arrival)));
    }

    [Test]
    public void The_last_day_of_the_calendar_has_no_slot()
    {
        var ship = Ship() with { RequestedArrival = DateTimeOffset.MaxValue };

        Assert.That(planner.Suggest(State, ship), Is.Null);
    }
}
