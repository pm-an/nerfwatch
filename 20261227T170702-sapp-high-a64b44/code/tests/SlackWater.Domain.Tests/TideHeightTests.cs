using static SlackWater.Domain.Tests.Harbours;

namespace SlackWater.Domain.Tests;

public sealed class TideHeightTests
{
    private readonly VisitPlanner _planner = new();

    [TestCase("2027-03-01 06:30", 4.400)]
    [TestCase("2027-03-01 08:00", 3.912)]
    [TestCase("2027-03-01 09:40", 2.562)]
    [TestCase("2027-03-01 00:20", 0.600)]
    [TestCase("2027-03-04 02:35", 0.900)]
    public void Follows_the_cosine_between_two_points(string at, decimal expected) =>
        Assert.That(_planner.TideHeight(Seed.Tides, Utc(at)), Is.EqualTo(expected));

    [TestCase("2027-03-01 00:19")]
    [TestCase("2027-03-04 02:36")]
    public void Is_unknown_outside_the_points(string at) =>
        Assert.That(_planner.TideHeight(Seed.Tides, Utc(at)), Is.Null);

    [Test]
    public void Is_unknown_without_points() => Assert.That(_planner.TideHeight([], Utc("2027-03-01 06:30")), Is.Null);

    [Test]
    public void Does_not_depend_on_the_order_of_the_points() =>
        Assert.That(_planner.TideHeight([.. Seed.Tides.Reverse()], Utc("2027-03-01 08:00")), Is.EqualTo(3.912m));
}
