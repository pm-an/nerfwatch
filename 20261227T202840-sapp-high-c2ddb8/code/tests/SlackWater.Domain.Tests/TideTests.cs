using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

internal sealed class TideTests
{
    private readonly VisitPlanner planner = new();

    [TestCase("2027-03-01 06:30", 4.400)]
    [TestCase("2027-03-01 08:00", 3.912)]
    [TestCase("2027-03-01 09:40", 2.562)]
    [TestCase("2027-03-01 00:20", 0.600)]
    [TestCase("2027-03-04 02:35", 0.900)]
    public void The_height_follows_a_cosine_between_two_points(string at, decimal height) =>
        Assert.That(planner.TideHeight(State.Tides, At(at)), Is.EqualTo(height));

    [TestCase("2027-03-01 00:19")]
    [TestCase("2027-03-04 02:36")]
    public void Outside_the_points_the_height_is_unknown(string at) =>
        Assert.That(planner.TideHeight(State.Tides, At(at)), Is.Null);

    [Test]
    public void Without_points_the_height_is_unknown() =>
        Assert.That(planner.TideHeight([], At("2027-03-01 08:00")), Is.Null);
}
