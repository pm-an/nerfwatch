using NUnit.Framework;
using static SlackWater.Domain.Tests.Seed;

namespace SlackWater.Domain.Tests;

public class TideTests
{
    private readonly VisitPlanner _planner = new();

    [TestCase(6, 30, 4.400)]
    [TestCase(8, 0, 3.912)]
    [TestCase(9, 40, 2.562)]
    public void Height_follows_the_cosine_between_two_points(int hour, int minute, decimal expected)
    {
        Assert.That(_planner.TideHeight(Tides, March(1, hour, minute)), Is.EqualTo(expected));
    }

    [Test]
    public void Height_is_unknown_outside_the_points()
    {
        Assert.Multiple(() =>
        {
            Assert.That(_planner.TideHeight(Tides, March(1, 0, 19)), Is.Null);
            Assert.That(_planner.TideHeight(Tides, March(4, 2, 36)), Is.Null);
            Assert.That(_planner.TideHeight([], March(1, 12)), Is.Null);
        });
    }

    [Test]
    public void Points_may_come_in_any_order()
    {
        Assert.That(_planner.TideHeight([.. Tides.Reverse()], March(1, 8)), Is.EqualTo(3.912m));
    }
}
