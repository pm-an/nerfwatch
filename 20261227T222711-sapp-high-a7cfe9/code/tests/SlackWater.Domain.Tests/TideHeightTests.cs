using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class TideHeightTests
{
    private readonly VisitPlanner _planner = new();

    [TestCase("03-01 06:30", 4.400)]
    [TestCase("03-01 08:00", 3.912)]
    [TestCase("03-01 09:40", 2.562)]
    [TestCase("03-01 00:20", 0.600)]
    [TestCase("03-04 02:35", 0.900)]
    public void Follows_a_cosine_between_two_points(string moment, double expected)
    {
        Assert.That(_planner.TideHeight(Seed.Tides, Seed.At(moment)), Is.EqualTo((decimal)expected));
    }

    [TestCase("03-01 00:19")]
    [TestCase("03-04 02:36")]
    public void Is_unknown_outside_the_points(string moment)
    {
        Assert.That(_planner.TideHeight(Seed.Tides, Seed.At(moment)), Is.Null);
    }
}
