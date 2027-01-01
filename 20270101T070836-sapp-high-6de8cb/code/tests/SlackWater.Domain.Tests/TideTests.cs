using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class TideTests
{
    private readonly VisitPlanner planner = new();

    [TestCase("2027-03-01 06:30", 4.400)]
    [TestCase("2027-03-01 08:00", 3.912)]
    [TestCase("2027-03-01 09:40", 2.562)]
    public void Height_follows_the_cosine_between_two_points(string at, decimal expected) =>
        Assert.That(planner.TideHeight(Seed.Tides, Seed.At(at)), Is.EqualTo(expected));

    [Test]
    public void Points_may_come_in_any_order() =>
        Assert.That(planner.TideHeight([.. Seed.Tides.Reverse()], Seed.At("2027-03-01 08:00")), Is.EqualTo(3.912m));

    [TestCase("2027-03-01 00:19")]
    [TestCase("2027-03-04 02:36")]
    public void Height_is_unknown_outside_the_points(string at) =>
        Assert.That(planner.TideHeight(Seed.Tides, Seed.At(at)), Is.Null);
}
