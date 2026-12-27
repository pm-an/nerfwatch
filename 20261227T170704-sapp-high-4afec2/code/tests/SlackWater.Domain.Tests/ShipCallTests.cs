using static SlackWater.Domain.Tests.Harbour;

namespace SlackWater.Domain.Tests;

public sealed class ShipCallTests
{
    private static readonly DateTimeOffset Now = At("2027-02-28 09:00");
    private static readonly Closure Fog = new(At("2027-03-01 09:30"), At("2027-03-01 09:45"), "Fog");

    [Test]
    public void Every_change_raises_the_revision_and_adds_one_event()
    {
        var call = NewCall();
        call.Plan(new Slot("A", At("2027-03-01 10:00")), Now);
        call.RequireNewPlan(Fog, Now);
        call.Plan(new Slot("B", At("2027-03-01 11:00")), Now);
        call.Cancel(Now);
        Assert.Multiple(() =>
        {
            Assert.That(call.Revision, Is.EqualTo(5));
            Assert.That(call.Events.Select(entry => entry.Kind), Is.EqualTo(new[]
            {
                CallEventKind.Created, CallEventKind.Planned, CallEventKind.ClosureAffected, CallEventKind.Replanned, CallEventKind.Cancelled,
            }));
        });
    }

    [Test]
    public void Call_that_needs_a_new_plan_remembers_its_place_but_does_not_hold_it()
    {
        var call = NewCall();
        call.Plan(new Slot("A", At("2027-03-01 10:00")), Now);
        Assert.That(call.CurrentStay, Is.EqualTo(new PlannedStay(call.PublicId, "A", At("2027-03-01 10:00"), call.Stay)));
        call.RequireNewPlan(Fog, Now);
        Assert.Multiple(() =>
        {
            Assert.That(call.Status, Is.EqualTo(CallStatus.NeedsReplan));
            Assert.That(call.PlannedBerth, Is.EqualTo("A"));
            Assert.That(call.CurrentStay, Is.Null);
        });
    }

    [TestCase("2027-03-01 10:00", true)]
    [TestCase("2027-03-01 08:00", false)]
    [TestCase("2027-03-01 06:30", true)]
    public void Closure_affects_a_ship_only_in_the_channel(string arrival, bool isAffected) =>
        Assert.That(ClosureImpact.Affects(Fog, Stay("A", arrival, 3), Seed.Rules), Is.EqualTo(isAffected));

    private static ShipCall NewCall()
    {
        var call = new ShipCall
        {
            VesselName = "Aurora",
            Length = 80m,
            Draught = 6.4m,
            NeedsShorePower = false,
            RequestedArrival = At("2027-03-01 10:00"),
            Stay = TimeSpan.FromHours(3),
            Priority = 1,
        };
        call.Register(Now);
        return call;
    }
}
