using NUnit.Framework;
using SlackWater.Domain;
using static SlackWater.Domain.Tests.Harbours;

namespace SlackWater.Domain.Tests;

public sealed class SuggestTests
{
    private readonly VisitPlanner _planner = new();

    [TestCase("2027-03-01 10:00", 3, "B", "2027-03-01 16:45")]
    [TestCase("2027-03-01 08:00", 9, "A", "2027-03-01 08:00")]
    public void Matches_the_worked_examples(string requested, int hours, string berth, string arrival)
    {
        var slot = _planner.Suggest(Seed(), Visit(requested, hours));

        Assert.That(slot, Is.EqualTo(new Slot(berth, At(arrival))));
    }

    [Test]
    public void Says_when_no_slot_fits()
    {
        Assert.That(_planner.Suggest(Seed(), Visit("2027-03-01 10:00", 5)), Is.Null);
    }

    [Test]
    public void Takes_the_shortest_berth_then_the_lowest_code()
    {
        var state = Seed() with { Berths = [new("A", 200, 9, false), new("C", 100, 9, false), new("B", 100, 9, false)] };

        var slot = _planner.Suggest(state, Visit("2027-03-01 06:00", 1, draught: 3));

        Assert.That(slot?.BerthCode, Is.EqualTo("B"));
    }

    [TestCase(48 * 60, true)]
    [TestCase((48 * 60) + 1, false)]
    public void Looks_48_hours_ahead_both_ends_included(int closedMinutes, bool found)
    {
        var requested = At("2027-03-01 06:00");
        var closure = new Closure(requested.AddHours(-2), requested.AddMinutes(closedMinutes - 60), "Works");
        var state = Seed() with { Closures = [closure] };

        var slot = _planner.Suggest(state, Visit("2027-03-01 06:00", 1, draught: 1));

        Assert.That(slot?.Arrival, Is.EqualTo(found ? requested.AddHours(48) : (DateTimeOffset?)null));
    }

    [Test]
    public void Copes_with_the_end_of_the_calendar()
    {
        var visit = new Visit(Guid.NewGuid(), decimal.MaxValue, decimal.MaxValue, false, DateTimeOffset.MaxValue, TimeSpan.FromDays(14));

        Assert.That(_planner.Suggest(Seed(), visit), Is.Null);
    }
}
