using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class SuggestTests
{
    private readonly VisitPlanner planner = new();

    [Test]
    public void Waits_for_the_next_high_water() =>
        Assert.That(planner.Suggest(State, Visit("2027-03-01 10:00", 3)), Is.EqualTo(new Slot("B", At("2027-03-01 16:45"))));

    [Test]
    public void Finds_nothing_for_a_stay_between_two_high_waters() =>
        Assert.That(planner.Suggest(State, Visit("2027-03-01 10:00", 5)), Is.Null);

    [Test]
    public void Takes_a_deeper_berth_for_a_stay_over_low_water() =>
        Assert.That(planner.Suggest(State, Visit("2027-03-01 08:00", 9)), Is.EqualTo(new Slot("A", At("2027-03-01 08:00"))));

    [Test]
    public void Takes_the_lowest_code_among_berths_of_the_same_length()
    {
        var state = State with { Berths = [new("E", 90, 9, false), new("D", 90, 9, false), new("A", 120, 9, false)] };

        Assert.That(planner.Suggest(state, Visit("2027-03-01 16:45", 3))?.BerthCode, Is.EqualTo("D"));
    }

    [TestCase("2027-03-03 09:00", true)]
    [TestCase("2027-03-03 09:05", false)]
    public void Tries_up_to_and_including_48_hours(string closedUntil, bool fits)
    {
        // A transit may start when the closure ends, so the first arrival is one hour later.
        var state = State with { Closures = [new(At("2027-03-01 00:00"), At(closedUntil), "Ice")] };

        var slot = planner.Suggest(state, Visit("2027-03-01 10:00", 3, draught: 3));

        Assert.That(slot, fits ? Is.EqualTo(new Slot("B", At("2027-03-03 10:00"))) : Is.Null);
    }

    [Test]
    public void Goes_around_ships_that_are_already_planned()
    {
        var state = State with { PlannedStays = [Stay("B", "2027-03-01 16:45", 3)] };

        // Its own exit has to wait until the other ship has left: 19:45 to 20:45.
        var visit = Visit("2027-03-01 10:00", 3);
        var slot = planner.Suggest(state, visit);

        Assert.That(slot, Is.Not.Null);
        Assert.That(slot!.Arrival, Is.GreaterThan(At("2027-03-01 16:45")));
        Assert.That(planner.Check(state, visit, slot.BerthCode, slot.Arrival), Is.Empty);
    }

    [Test]
    public void Finds_nothing_at_the_end_of_time()
    {
        var visit = Visit("2027-03-01 10:00", 3) with { RequestedArrival = DateTimeOffset.MaxValue };

        Assert.That(planner.Suggest(State, visit), Is.Null);
    }
}
