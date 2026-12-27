using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class HarbourStateExtensionsTests
{
    [Test]
    public void A_new_stay_replaces_the_one_its_call_had()
    {
        var (moved, other) = (Stay("A", "2027-03-01 10:00"), Stay("B", "2027-03-01 12:00"));
        var state = State with { PlannedStays = [moved, other] };

        Assert.That(state.WithStays([moved with { BerthCode = "C" }]).PlannedStays, Is.EquivalentTo(new[] { other, moved with { BerthCode = "C" } }));
    }

    [Test]
    public void A_closure_hits_the_stays_with_a_transit_in_it()
    {
        var (arriving, alongside, leaving) = (Stay("A", "2027-03-01 13:00"), Stay("B", "2027-03-01 09:00", 24), Stay("C", "2027-03-01 08:00", 4));
        var done = Stay("C", "2027-03-01 07:00", 4);
        var state = State with { PlannedStays = [arriving, alongside, leaving, done] };

        var hit = state.StaysHitBy(new Closure(At("2027-03-01 12:00"), At("2027-03-01 14:00"), "Dredging"));

        Assert.That(hit, Is.EquivalentTo(new[] { arriving, leaving }));
    }
}
