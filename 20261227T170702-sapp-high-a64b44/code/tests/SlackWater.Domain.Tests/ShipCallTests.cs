using SlackWater.Domain.Calls;
using static SlackWater.Domain.Tests.Harbours;

namespace SlackWater.Domain.Tests;

public sealed class ShipCallTests
{
    [Test]
    public void Every_change_raises_the_revision_and_is_recorded_once()
    {
        var call = NewCall();
        call.Plan("A", Utc("2027-03-01 08:00"));
        call.Plan("C", Utc("2027-03-01 09:00"));
        call.LoseSlotTo(new Closure(Utc("2027-03-01 08:00"), Utc("2027-03-01 09:00"), "Dredging"));
        call.Plan("B", Utc("2027-03-01 17:00"));
        call.Cancel();

        Assert.That(call.Revision, Is.EqualTo(6));
        Assert.That(
            call.TakeChanges().Select(change => change.Kind),
            Is.EqualTo(new[]
            {
                CallEventKind.Created, CallEventKind.Planned, CallEventKind.Replanned, CallEventKind.ClosureAffected,
                CallEventKind.Replanned, CallEventKind.Cancelled,
            }));
        Assert.That(call.TakeChanges(), Is.Empty);
    }

    [Test]
    public void Closure_keeps_the_old_slot_for_reference()
    {
        var call = NewCall();
        call.Plan("A", Utc("2027-03-01 08:00"));

        call.LoseSlotTo(new Closure(Utc("2027-03-01 07:00"), Utc("2027-03-01 09:00"), "Dredging"));

        Assert.That(
            (call.Status, call.PlannedBerth, call.PlannedArrival),
            Is.EqualTo((CallStatus.NeedsReplan, "A", Utc("2027-03-01 08:00"))));
    }

    [Test]
    public void Accepts_changes_on_its_own_revision_until_it_is_cancelled()
    {
        var call = NewCall();

        Assert.That(call.Accepts(1), Is.True);
        Assert.That(call.Accepts(0), Is.False);
        call.Cancel();
        Assert.That(call.Accepts(2), Is.False);
    }

    [TestCase("2027-03-01 07:55", "2027-03-01 08:05", true)]
    [TestCase("2027-03-01 08:00", "2027-03-01 11:00", false)]
    [TestCase("2027-03-01 11:59", "2027-03-01 20:00", true)]
    public void Closure_affects_calls_in_transit_only(string from, string to, bool affected)
    {
        var stay = Stay("A", "2027-03-01 08:00", 3);

        var calls = ClosureEffect.AffectedCalls(
            Seed with { PlannedStays = [stay] }, new Closure(Utc(from), Utc(to), "Dredging"));

        Assert.That(calls.Contains(stay.CallId), Is.EqualTo(affected));
    }

    private static ShipCall NewCall() => ShipCall.Register("Tern", 80, 6.4m, false, Utc("2027-03-01 08:00"), 180, 3);
}
