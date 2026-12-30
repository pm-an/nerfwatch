using static SlackWater.Domain.Tests.TestHarbour;

namespace SlackWater.Domain.Tests;

internal sealed class ShipCallTests
{
    private static readonly DateTimeOffset Now = At("2027-02-01 12:00");
    private static readonly Slot Slot = new("B", At("2027-03-01 08:00"));

    [Test]
    public void EveryChange_RaisesTheRevisionAndIsRemembered()
    {
        var call = ShipCall.Create("Aurora", Ship("2027-03-01 08:00"), 1, Now);
        call.Plan(Slot, Now);
        call.LosePlanTo(new Closure(At("2027-03-01 07:00"), At("2027-03-01 08:00"), "Fog"), Now);
        call.Plan(Slot, Now);
        call.Cancel(Now);

        CallEventKind[] kinds =
        [
            CallEventKind.Created,
            CallEventKind.Planned,
            CallEventKind.ClosureAffected,
            CallEventKind.Replanned,
            CallEventKind.Cancelled,
        ];
        Assert.That(call.History.Select(entry => entry.Kind), Is.EqualTo(kinds));
        Assert.That(call.Revision, Is.EqualTo(5));
    }

    [Test]
    public void LosingThePlan_KeepsItForReferenceButFreesTheBerth()
    {
        var call = ShipCall.Create("Aurora", Ship("2027-03-01 08:00"), 1, Now);
        call.Plan(Slot, Now);
        Assert.That(call.ToPlannedStay()?.BerthCode, Is.EqualTo("B"));

        call.LosePlanTo(new Closure(At("2027-03-01 07:00"), At("2027-03-01 08:00"), "Fog"), Now);

        Assert.That(call.PlannedBerth, Is.EqualTo("B"));
        Assert.That(call.PlannedArrival, Is.EqualTo(Slot.Arrival));
        Assert.That(call.ToPlannedStay(), Is.Null);
    }

    [Test]
    public void ACall_ChangesOnlyForWhoSawItsLatestRevision()
    {
        var call = ShipCall.Create("Aurora", Ship("2027-03-01 08:00"), 1, Now);
        Assert.That(call.CanChange(1), Is.True);
        Assert.That(call.CanChange(2), Is.False);

        call.Cancel(Now);

        Assert.That(call.CanChange(2), Is.False);
    }

    [Test]
    public void VisitsPlannedTogether_AreCheckedAgainstEachOther()
    {
        var first = Ship("2027-03-01 08:00");
        var second = Ship("2027-03-01 08:00", length: 100);
        var planner = new VisitPlanner();

        Assert.That(planner.CheckTogether(Seed, [(first, Slot)]), Is.Empty);
        Assert.That(
            planner.CheckTogether(Seed, [(first, Slot), (second, Slot)]),
            Is.EquivalentTo(new[] { ViolationCodes.BerthLength, ViolationCodes.BerthOccupied, ViolationCodes.ChannelBusy }));
    }
}
