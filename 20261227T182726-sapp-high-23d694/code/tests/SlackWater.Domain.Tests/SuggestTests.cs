using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class SuggestTests
{
    private readonly VisitPlanner _planner = new();

    [TestCase("2027-03-01 10:00", 3, "B", "2027-03-01 16:45")]
    [TestCase("2027-03-01 08:00", 9, "A", "2027-03-01 08:00")]
    public void The_first_valid_arrival_wins(string requested, double hours, string berth, string arrival) =>
        Assert.That(_planner.Suggest(State, Visit(requested, hours, draught: 6.4m)), Is.EqualTo(new Slot(berth, At(arrival))));

    [Test]
    public void There_is_no_slot_when_the_stay_misses_every_high_water() =>
        Assert.That(_planner.Suggest(State, Visit("2027-03-01 10:00", 5, draught: 6.4m)), Is.Null);

    [Test]
    public void The_shortest_berth_that_fits_wins_and_then_the_lowest_code()
    {
        var state = State with { Berths = [new Berth("D", 90, 5, false), new Berth("A", 120, 5, false), new Berth("B", 90, 5, false)] };

        Assert.That(_planner.Suggest(state, Visit("2027-03-01 10:00"))?.BerthCode, Is.EqualTo("B"));
    }

    [TestCase("2027-03-03 11:00", true)]
    [TestCase("2027-03-03 11:01", false)]
    public void The_last_arrival_to_try_is_48_hours_after_the_request(string closedUntil, bool found)
    {
        var state = State with { Closures = [new Closure(At("2027-03-01 00:00"), At(closedUntil), "Storm")] };

        Assert.That(
            _planner.Suggest(state, Visit("2027-03-01 12:00")),
            Is.EqualTo(found ? new Slot("B", At("2027-03-03 12:00")) : null));
    }

    [Test]
    public void Arrivals_are_tried_in_steps_of_five_minutes_from_the_request()
    {
        var state = State with { Closures = [new Closure(At("2027-03-01 08:00"), At("2027-03-01 11:00"), "Storm")] };

        Assert.That(_planner.Suggest(state, Visit("2027-03-01 11:58"))?.Arrival, Is.EqualTo(At("2027-03-01 12:03")));
    }

    [Test]
    public void A_request_at_the_end_of_time_has_no_slot()
    {
        var visit = Visit("2027-03-01 10:00") with { RequestedArrival = DateTimeOffset.MaxValue };

        Assert.That(_planner.Suggest(State, visit), Is.Null);
    }
}
