using NUnit.Framework;
using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class SuggestTests
{
    private readonly VisitPlanner _planner = new();

    [TestCase("2027-03-01 10:00", 3, "B", "2027-03-01 16:45")]
    [TestCase("2027-03-01 08:00", 9, "A", "2027-03-01 08:00")]
    public void Worked_examples(string requested, int hours, string berth, string arrival) =>
        Assert.That(_planner.Suggest(State(), Visit(requested, hours)), Is.EqualTo(new Slot(berth, At(arrival))));

    [Test]
    public void No_slot_when_the_stay_fits_no_tide() =>
        Assert.That(_planner.Suggest(State(), Visit("2027-03-01 10:00", 5)), Is.Null);

    [TestCase("2027-03-03 00:00", true)]
    [TestCase("2027-03-03 00:05", false)]
    public void The_last_moment_of_the_window_is_tried(string reopening, bool found)
    {
        // Deep water throughout, so only the closure decides: the first arrival is an hour after it.
        var tides = Tides.Select(tide => tide with { Height = 9 }).ToArray();
        var state = State() with { Tides = tides, Closures = [new(At("2027-03-01 00:00"), At(reopening), "storm")] };

        var slot = _planner.Suggest(state, Visit("2027-03-01 01:00", 1, draught: 3));

        Assert.That(slot?.Arrival, Is.EqualTo(found ? At("2027-03-03 01:00") : null));
    }

    [Test]
    public void The_end_of_the_calendar_has_no_slot() =>
        Assert.That(
            _planner.Suggest(State(), Visit("2027-03-01 00:00", 3) with { RequestedArrival = DateTimeOffset.MaxValue }),
            Is.Null);
}
