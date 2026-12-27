using NUnit.Framework;
using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class TideHeightTests
{
    private readonly VisitPlanner _planner = new();

    [TestCase("2027-03-01 06:30", 4.400)]
    [TestCase("2027-03-01 08:00", 3.912)]
    [TestCase("2027-03-01 09:40", 2.562)]
    [TestCase("2027-03-01 00:20", 0.600)]
    [TestCase("2027-03-04 02:35", 0.900)]
    public void Height_follows_the_cosine_between_neighbouring_points(string at, double expected) =>
        Assert.That(_planner.TideHeight(Tides, At(at)), Is.EqualTo((decimal)expected));

    [TestCase("2027-03-01 00:19")]
    [TestCase("2027-03-04 02:36")]
    public void Height_is_unknown_outside_the_points(string at) =>
        Assert.That(_planner.TideHeight(Tides, At(at)), Is.Null);

    [Test]
    public void Points_may_come_in_any_order() =>
        Assert.That(_planner.TideHeight([.. Tides.Reverse()], At("2027-03-01 08:00")), Is.EqualTo(3.912m));
}
