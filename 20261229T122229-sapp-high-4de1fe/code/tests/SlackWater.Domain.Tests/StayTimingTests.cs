using NUnit.Framework;
using SlackWater.Domain;
using static SlackWater.Domain.Tests.Harbours;

namespace SlackWater.Domain.Tests;

public sealed class StayTimingTests
{
    private static readonly PlannedStay Stay = new(Guid.NewGuid(), "C", At("2027-03-01 06:00"), TimeSpan.FromHours(3));

    [TestCase("2027-03-01 04:00", "2027-03-01 05:00", false)]
    [TestCase("2027-03-01 04:00", "2027-03-01 05:01", true)]
    [TestCase("2027-03-01 09:59", "2027-03-01 11:00", true)]
    [TestCase("2027-03-01 10:00", "2027-03-01 11:00", false)]
    public void Sees_the_visit_from_the_first_transit_to_the_last(string from, string to, bool inView)
    {
        Assert.That(StayTiming.VisitOverlaps([SeedRules], Stay, At(from), At(to)), Is.EqualTo(inView));
    }

    [Test]
    public void Does_not_count_the_stay_as_a_transit()
    {
        var closure = new Closure(At("2027-03-01 07:00"), At("2027-03-01 08:00"), "Survey");

        Assert.That(StayTiming.TransitOverlaps([SeedRules], Stay, closure), Is.False);
    }
}
