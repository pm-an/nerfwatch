using NUnit.Framework;
using SlackWater.Domain.Calls;

namespace SlackWater.Domain.Tests;

public class ShipCallTests
{
    private static ShipCall NewCall() =>
        new(Guid.NewGuid(), "Tern", 60, 3, false, Seed.At("03-01T06:00"), 240, 1);

    [Test]
    public void A_new_call_waits_at_revision_one()
    {
        var call = NewCall();

        Assert.That((call.Status, call.Revision, call.PlannedBerth), Is.EqualTo((CallStatus.Waiting, 1, (string?)null)));
    }

    [Test]
    public void The_first_plan_is_planned_and_later_ones_are_replanned()
    {
        var call = NewCall();

        var first = call.Plan("A", Seed.At("03-01T06:00"));
        var second = call.Plan("B", Seed.At("03-01T07:00"));

        Assert.That(
            (first, second, call.PlannedBerth, call.Revision),
            Is.EqualTo((CallEventKind.Planned, CallEventKind.Replanned, "B", 3)));
    }

    [Test]
    public void Cancelling_drops_the_plan_and_ends_all_changes()
    {
        var call = NewCall();
        call.Plan("A", Seed.At("03-01T06:00"));

        call.Cancel();

        Assert.Multiple(() =>
        {
            Assert.That((call.Status, call.PlannedBerth, call.PlannedArrival), Is.EqualTo((CallStatus.Cancelled, (string?)null, (DateTimeOffset?)null)));
            Assert.That(call.Cancel, Throws.InvalidOperationException);
            Assert.That(() => call.Plan("A", Seed.At("03-01T06:00")), Throws.InvalidOperationException);
        });
    }

    // Planned 08:00 for four hours: transits 07:00-08:00 and 12:00-13:00.
    [TestCase("03-01T07:30", "03-01T07:31", true)]
    [TestCase("03-01T12:59", "03-01T14:00", true)]
    [TestCase("03-01T08:00", "03-01T12:00", false)]
    [TestCase("03-01T13:00", "03-01T14:00", false)]
    public void A_closure_blocks_a_planned_call_through_its_transits(string from, string to, bool blocked)
    {
        var call = NewCall();
        call.Plan("A", Seed.At("03-01T08:00"));

        var closure = new Closure(Seed.At(from), Seed.At(to), "Works");

        Assert.That(call.IsBlockedBy(closure, [Seed.Rules]), Is.EqualTo(blocked));
    }

    [Test]
    public void A_call_to_replan_keeps_its_plan_and_is_no_longer_blocked()
    {
        var call = NewCall();
        call.Plan("A", Seed.At("03-01T08:00"));

        call.RequireReplan();

        var closure = new Closure(Seed.At("03-01T07:00"), Seed.At("03-01T09:00"), "Works");
        Assert.That(
            (call.Status, call.PlannedBerth, call.IsBlockedBy(closure, [Seed.Rules])),
            Is.EqualTo((CallStatus.NeedsReplan, "A", false)));
    }
}
