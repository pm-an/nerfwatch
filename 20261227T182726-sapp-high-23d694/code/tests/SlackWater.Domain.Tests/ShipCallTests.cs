using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class ShipCallTests
{
    private static readonly DateTimeOffset Now = At("2027-02-01 12:00");

    [Test]
    public void Every_change_raises_the_revision_and_is_told()
    {
        var (call, created) = ShipCall.Create("Aurora", Visit("2027-03-01 10:00"), 2, Now);

        var planned = call.Plan("A", At("2027-03-01 11:00"), Now);
        var affected = call.LosePlanTo(new Closure(At("2027-03-01 10:00"), At("2027-03-01 11:00"), "Dredging"), Now);
        var replanned = call.Plan("B", At("2027-03-01 12:00"), Now);
        var cancelled = call.Cancel(Now);

        Assert.Multiple(() =>
        {
            Assert.That(call.Revision, Is.EqualTo(5));
            Assert.That(
                new[] { created, planned, affected, replanned, cancelled }.Select(change => change.Kind),
                Is.EqualTo(new[]
                {
                    CallEventKind.Created, CallEventKind.Planned, CallEventKind.ClosureAffected, CallEventKind.Replanned, CallEventKind.Cancelled,
                }));
            Assert.That(affected.Details, Does.Contain("Dredging"));
        });
    }

    [Test]
    public void A_closure_leaves_the_old_plan_for_reference()
    {
        var (call, _) = ShipCall.Create("Aurora", Visit("2027-03-01 10:00"), 1, Now);
        call.Plan("A", At("2027-03-01 11:00"), Now);

        call.LosePlanTo(new Closure(At("2027-03-01 10:00"), At("2027-03-01 11:00"), "Dredging"), Now);

        Assert.That((call.Status, call.PlannedBerth, call.PlannedArrival), Is.EqualTo((CallStatus.NeedsReplan, "A", (DateTimeOffset?)At("2027-03-01 11:00"))));
    }

    [Test]
    public void Only_the_latest_revision_of_a_call_that_is_not_cancelled_accepts_a_change()
    {
        var (call, _) = ShipCall.Create("Aurora", Visit("2027-03-01 10:00"), 1, Now);
        var accepted = (call.AcceptsChange(1), call.AcceptsChange(2));
        call.Cancel(Now);

        Assert.That((accepted, call.AcceptsChange(2)), Is.EqualTo(((true, false), false)));
    }
}
