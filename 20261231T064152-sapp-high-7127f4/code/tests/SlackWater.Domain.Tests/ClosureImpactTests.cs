using static SlackWater.Domain.Tests.TestHarbour;

namespace SlackWater.Domain.Tests;

public sealed class ClosureImpactTests
{
    [Test]
    public void Only_stays_with_a_transit_in_the_closure_are_hit()
    {
        var arriving = Planned("A", "2027-03-01 08:00", 4);
        var leaving = Planned("B", "2027-03-01 05:00", 2);
        var alongside = Planned("C", "2027-03-01 06:00", 6);
        var closure = new Closure(At("2027-03-01 07:30"), At("2027-03-01 08:30"), "Dredging");

        var hit = ClosureImpact.StaysHitBy(closure, Seed.Rules, [arriving, leaving, alongside]);

        Assert.That(hit, Is.EqualTo(new[] { arriving, leaving }));
    }
}
