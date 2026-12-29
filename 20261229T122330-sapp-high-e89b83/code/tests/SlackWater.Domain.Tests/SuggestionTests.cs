using static SlackWater.Domain.Tests.Seed;

namespace SlackWater.Domain.Tests;

public sealed class SuggestionTests
{
    private readonly VisitPlanner _planner = new();

    [TestCase("2027-03-01 10:00", 3, "2027-03-01 16:45", "B")]
    [TestCase("2027-03-01 08:00", 9, "2027-03-01 08:00", "A")]
    public void Takes_the_first_arrival_with_a_valid_berth(string requested, int hours, string arrival, string berth) =>
        Assert.That(_planner.Suggest(Harbour, DeepShip(requested, hours)), Is.EqualTo(new Slot(berth, At(arrival))));

    [Test]
    public void Says_so_when_nothing_fits() =>
        Assert.That(_planner.Suggest(Harbour, DeepShip("2027-03-01 10:00", 5)), Is.Null);

    [Test]
    public void Prefers_the_shortest_berth_and_then_the_lowest_code()
    {
        var harbour = Harbour with { Berths = [new("Z", 90, 9, true), new("C", 80.1m, 9, true), new("Y", 90, 9, true), new("A", 200, 9, true)] };

        Assert.That(_planner.Suggest(harbour, ShallowShip("2027-03-01 10:00"))!.BerthCode, Is.EqualTo("Y"));
    }

    [TestCase("2027-03-01 02:00", "2027-03-03 01:00", "2027-03-03 02:00")]
    [TestCase("2027-03-01 02:00", "2027-03-03 01:01", null)]
    public void Tries_48_hours_and_not_longer(string requested, string closedUntil, string? arrival)
    {
        var harbour = Harbour with { Closures = [new(At("2027-03-01 00:00"), At(closedUntil), "Storm")] };

        Assert.That(_planner.Suggest(harbour, ShallowShip(requested))?.Arrival, Is.EqualTo(arrival is null ? null : (DateTimeOffset?)At(arrival)));
    }

    [Test]
    public void Has_no_slot_for_a_ship_that_comes_at_the_end_of_time()
    {
        var visit = ShallowShip("2027-03-01 10:00") with { RequestedArrival = DateTimeOffset.MaxValue };

        Assert.That(_planner.Suggest(Harbour, visit), Is.Null);
    }
}
