using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class SuggestionTests
{
    private readonly VisitPlanner planner = new();

    [TestCase("2027-03-01 10:00", 3, "2027-03-01 16:45", "B")]
    [TestCase("2027-03-01 08:00", 9, "2027-03-01 08:00", "A")]
    public void Is_the_first_arrival_with_a_valid_berth(string requested, double hours, string arrival, string berth) =>
        Assert.That(planner.Suggest(State, Ship(requested, hours)), Is.EqualTo(new Slot(berth, At(arrival))));

    [Test]
    public void Is_missing_when_the_stay_is_too_long_for_one_high_water_and_too_short_for_the_next() =>
        Assert.That(planner.Suggest(State, Ship("2027-03-01 10:00", 5)), Is.Null);

    [Test]
    public void Prefers_the_shortest_berth_and_then_the_lowest_code()
    {
        var berths = new[] { new Berth("Z", 100, 9, false), new Berth("D", 90, 9, false), new Berth("C", 90, 9, false) };
        var slot = planner.Suggest(State with { Berths = berths }, Barge("2027-03-01 08:00", 2));
        Assert.That(slot?.BerthCode, Is.EqualTo("C"));
    }

    [TestCase("2027-03-03 08:00", "2027-03-03 08:00")]
    [TestCase("2027-03-03 08:05", null)]
    public void Looks_ahead_48_hours_and_no_further(string reopened, string? expected)
    {
        var state = State.Closed("2027-03-01 00:00", reopened) with { Rules = [Rules with { Transit = TimeSpan.FromMinutes(5) }] };
        var visit = Barge("2027-03-01 08:05", 2);
        Assert.That(planner.Suggest(state, visit)?.Arrival, Is.EqualTo(expected is null ? null : At(expected).AddMinutes(5)));
    }
}
