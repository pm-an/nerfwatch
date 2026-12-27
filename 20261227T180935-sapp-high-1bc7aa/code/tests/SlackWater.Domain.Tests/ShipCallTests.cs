using SlackWater.Domain;
using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class ShipCallTests
{
    private static readonly DateTimeOffset Now = At("2027-02-28 12:00");

    [Test]
    public void Every_change_raises_the_revision_and_tells_what_happened()
    {
        var created = ShipCall.Create("Meridian", Ship("2027-03-01 08:00", 2), 3, Now);
        var call = created.Call;
        var planned = call.Plan("A", At("2027-03-01 08:00"), Now);
        var hit = call.LosePlanTo(new Closure(At("2027-03-01 07:00"), At("2027-03-01 09:00"), "Storm"), Now);
        var replanned = call.Plan("C", At("2027-03-01 10:00"), Now);
        var cancelled = call.Cancel(Now);

        Assert.That(
            new[] { created, planned, hit, replanned, cancelled }.Select(change => change.Kind),
            Is.EqualTo(new[] { CallEventKind.Created, CallEventKind.Planned, CallEventKind.ClosureAffected, CallEventKind.Replanned, CallEventKind.Cancelled }));
        Assert.That(planned.Details, Is.EqualTo("Berth A, 2027-03-01 08:00 UTC"));
        Assert.That(hit.Details, Does.EndWith("Storm"));
        Assert.That(call.Revision, Is.EqualTo(5));
        Assert.That(call.Status, Is.EqualTo(CallStatus.Cancelled));
    }

    [Test]
    public void Closure_keeps_the_old_berth_and_time_for_reference()
    {
        var call = ShipCall.Create("Meridian", Ship("2027-03-01 08:00", 2), 3, Now).Call;
        call.Plan("A", At("2027-03-01 08:00"), Now);
        call.LosePlanTo(new Closure(At("2027-03-01 07:00"), At("2027-03-01 09:00"), "Storm"), Now);

        Assert.That(call.Status, Is.EqualTo(CallStatus.NeedsReplan));
        Assert.That((call.PlannedBerth, call.PlannedArrival), Is.EqualTo(("A", At("2027-03-01 08:00"))));
    }
}
