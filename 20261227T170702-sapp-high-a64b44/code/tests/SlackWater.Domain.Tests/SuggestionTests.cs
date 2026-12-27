using static SlackWater.Domain.Tests.Harbours;

namespace SlackWater.Domain.Tests;

public sealed class SuggestionTests
{
    private readonly VisitPlanner _planner = new();

    [TestCase("2027-03-01 10:00", 3, "B", "2027-03-01 16:45")]
    [TestCase("2027-03-01 08:00", 9, "A", "2027-03-01 08:00")]
    public void Takes_the_first_arrival_with_a_valid_berth(string requested, double hours, string berth, string arrival) =>
        Assert.That(_planner.Suggest(Seed, Visit(requested, hours)), Is.EqualTo(new Slot(berth, Utc(arrival))));

    [Test]
    public void Is_empty_when_no_high_water_fits() =>
        Assert.That(_planner.Suggest(Seed, Visit("2027-03-01 10:00", 5)), Is.Null);

    [Test]
    public void Takes_the_lowest_code_among_equally_short_berths()
    {
        var harbour = Seed with { Berths = [C, A with { Code = "D" }, A] };

        Assert.That(_planner.Suggest(harbour, Visit("2027-03-01 08:00"))?.BerthCode, Is.EqualTo("A"));
    }

    [TestCase("2027-03-03 08:00", true)]
    [TestCase("2027-03-03 08:05", false)]
    public void Looks_ahead_for_exactly_48_hours(string reopening, bool found)
    {
        var harbour = Seed with { Closures = [new Closure(Utc("2027-03-01 00:00"), Utc(reopening).AddHours(-1), "Works")] };

        var slot = _planner.Suggest(harbour, Visit("2027-03-01 08:00", 2, 3));

        Assert.That(slot?.Arrival, found ? Is.EqualTo(Utc(reopening)) : Is.Null);
    }

    [Test]
    public void Moves_past_other_ships()
    {
        var harbour = Seed with { PlannedStays = [Stay("B", "2027-03-01 08:00")] };

        Assert.That(_planner.Suggest(harbour, Visit("2027-03-01 08:00", 3, 3)), Is.EqualTo(new Slot("A", Utc("2027-03-01 09:00"))));
    }

    [Test]
    public void Survives_a_request_at_the_end_of_the_calendar()
    {
        var visit = Visit("2027-03-01 08:00") with { RequestedArrival = DateTimeOffset.MaxValue };

        Assert.That(_planner.Suggest(Seed, visit), Is.Null);
    }
}
