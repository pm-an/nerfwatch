using static SlackWater.Domain.Tests.TestHarbour;

namespace SlackWater.Domain.Tests;

internal sealed class VisitPlannerTests
{
    private readonly VisitPlanner _planner = new();

    [TestCase("2027-03-01 06:30", 4.400)]
    [TestCase("2027-03-01 08:00", 3.912)]
    [TestCase("2027-03-01 09:40", 2.562)]
    [TestCase("2027-03-01 00:20", 0.600)]
    [TestCase("2027-03-04 02:35", 0.900)]
    public void TideHeight_FollowsTheCosine(string time, decimal height) =>
        Assert.That(_planner.TideHeight(Seed.Tides, At(time)), Is.EqualTo(height));

    [TestCase("2027-03-01 00:19")]
    [TestCase("2027-03-04 02:36")]
    public void TideHeight_IsUnknownOutsideThePoints(string time) =>
        Assert.That(_planner.TideHeight(Seed.Tides, At(time)), Is.Null);

    [Test]
    public void TideHeight_DoesNotDependOnTheOrderOfThePoints() =>
        Assert.That(_planner.TideHeight([.. Seed.Tides.Reverse()], At("2027-03-01 08:00")), Is.EqualTo(3.912m));

    [TestCase("2027-03-01 01:20", new string[0])]
    [TestCase("2027-03-01 01:19", new[] { ViolationCodes.TideUnknown })]
    [TestCase("2027-03-03 22:35", new string[0])]
    [TestCase("2027-03-03 22:36", new[] { ViolationCodes.TideUnknown })]
    public void Tide_CoversBothTransits(string arrival, string[] expected) =>
        Assert.That(Check(Seed, Ship(arrival), "A", arrival), Is.EqualTo(expected));

    [TestCase(120, 1.1, new string[0])]
    [TestCase(109.1, 0, new[] { ViolationCodes.BerthLength })]
    [TestCase(109, 0, new string[0])]
    public void Berth_IsATenthLongerThanTheShip(decimal length, decimal factor, string[] expected)
    {
        var ship = Ship("2027-03-01 08:00", length: factor == 0 ? length : length / factor);

        Assert.That(Check(Seed, ship, "A", "2027-03-01 08:00"), Is.EqualTo(expected));
    }

    [TestCase("A", new string[0])]
    [TestCase("B", new[] { ViolationCodes.BerthPower })]
    public void Berth_HasPowerWhenTheShipNeedsIt(string berth, string[] expected) =>
        Assert.That(Check(Seed, Ship("2027-03-01 08:00", needsPower: true), berth, "2027-03-01 08:00"), Is.EqualTo(expected));

    // At 08:00 the tide is 3.912, so the channel is 8.912 deep and leaves 7.912 for the ship.
    [TestCase(7.912, new string[0])]
    [TestCase(7.913, new[] { ViolationCodes.ChannelDepth })]
    public void Channel_IsDeepEnoughThroughoutTheWayIn(decimal draught, string[] expected)
    {
        var ship = Ship("2027-03-01 08:00", hours: 10.5, draught: draught);

        // The lowest tide on the way in is at its end. The way out, around the next high water, is higher.
        Assert.That(Check(Seed, ship, "C", "2027-03-01 08:00"), Is.EqualTo(expected));
    }

    // Low water of 0.8 falls in the stay: berth B is then 5.8 deep and leaves 5.5 for the ship.
    [TestCase(5.5, new string[0])]
    [TestCase(5.501, new[] { ViolationCodes.BerthDepth })]
    public void Berth_IsDeepEnoughAtTheLowestTideOfTheStay(decimal draught, string[] expected) =>
        Assert.That(
            Check(Seed, Ship("2027-03-01 08:00", hours: 9, draught: draught), "B", "2027-03-01 08:00"),
            Is.EqualTo(expected));

    // The other ship lies from 08:00 to 11:00, so 11:30 is the first and 04:30 the last arrival for three hours.
    [TestCase("2027-03-01 04:30", false)]
    [TestCase("2027-03-01 04:31", true)]
    [TestCase("2027-03-01 11:29", true)]
    [TestCase("2027-03-01 11:30", false)]
    public void Berth_IsFreeForTheTurnaroundBetweenStays(string arrival, bool isOccupied)
    {
        var state = Seed.With(OtherStay("A", "2027-03-01 08:00"));

        Assert.That(Check(state, Ship(arrival), "A", arrival).Contains(ViolationCodes.BerthOccupied), Is.EqualTo(isOccupied));
        Assert.That(Check(state, Ship(arrival), "C", arrival), Does.Not.Contain(ViolationCodes.BerthOccupied));
    }

    // The other ship moves from 07:00 to 08:00 and from 11:00 to 12:00.
    [TestCase("2027-03-01 09:00", 1, false)]
    [TestCase("2027-03-01 08:59", 1, true)]
    [TestCase("2027-03-01 09:01", 1, true)]
    [TestCase("2027-03-01 13:00", 1, false)]
    [TestCase("2027-03-01 12:59", 1, true)]
    public void Channel_TakesOneTransitAtATime(string arrival, double hours, bool isBusy)
    {
        var state = Seed.With(OtherStay("A", "2027-03-01 08:00"));

        var broken = Check(state, Ship(arrival, hours), "C", arrival);

        Assert.That(broken, Is.EqualTo(isBusy ? [ViolationCodes.ChannelBusy] : Array.Empty<string>()));
    }

    // The ship moves from 07:00 to 08:00 and from 11:00 to 12:00.
    [TestCase("06:00", "07:00", false)]
    [TestCase("06:00", "07:01", true)]
    [TestCase("08:00", "11:00", false)]
    [TestCase("11:59", "13:00", true)]
    [TestCase("12:00", "13:00", false)]
    public void Closure_StopsTransitsOnly(string from, string to, bool isClosed)
    {
        var closure = new Closure(At($"2027-03-01 {from}"), At($"2027-03-01 {to}"), "Fog");

        var broken = Check(Seed with { Closures = [closure] }, Ship("2027-03-01 08:00"), "A", "2027-03-01 08:00");

        Assert.That(broken, Is.EqualTo(isClosed ? [ViolationCodes.HarbourClosed] : Array.Empty<string>()));
    }

    [Test]
    public void Check_NamesEveryBrokenRuleOnce()
    {
        var arrival = "2027-03-01 12:30";
        var state = Seed.With(OtherStay("B", arrival)) with
        {
            Closures = [new(At("2027-03-01 11:00"), At("2027-03-01 16:00"), "Fog")],
        };

        var broken = Check(state, Ship(arrival, draught: 7, length: 100, needsPower: true), "B", arrival);

        string[] expected =
        [
            ViolationCodes.BerthLength,
            ViolationCodes.BerthPower,
            ViolationCodes.ChannelDepth,
            ViolationCodes.BerthDepth,
            ViolationCodes.BerthOccupied,
            ViolationCodes.ChannelBusy,
            ViolationCodes.HarbourClosed,
        ];
        Assert.That(broken, Is.EqualTo(expected));
    }

    [Test]
    public void Check_LeavesOutDepthWhenTheTideIsUnknown() =>
        Assert.That(
            Check(Seed, Ship("2027-05-01 08:00", draught: 50, length: 500), "A", "2027-05-01 08:00"),
            Is.EqualTo(new[] { ViolationCodes.TideUnknown, ViolationCodes.BerthLength }));

    [Test]
    public void Check_IgnoresTheShipsOwnEarlierStay()
    {
        var ship = Ship("2027-03-01 08:00");
        var state = Seed.With(new PlannedStay(ship.CallId, "A", At("2027-03-01 08:00"), ship.Stay));

        Assert.That(Check(state, ship, "A", "2027-03-01 08:30"), Is.Empty);
    }

    [Test]
    public void Check_UsesTheRulesOfEachShipsOwnArrival()
    {
        var later = Rules with { ValidFrom = At("2027-03-01 09:00"), Transit = TimeSpan.FromMinutes(15) };
        var state = Seed with { Rules = [later, Rules] };

        // The other ship arrives under the first rules and leaves with a transit of an hour, until 12:00.
        var withOther = state.With(OtherStay("A", "2027-03-01 08:00"));

        Assert.Multiple(() =>
        {
            Assert.That(Check(withOther, Ship("2027-03-01 12:14"), "C", "2027-03-01 12:14"), Is.EqualTo(new[] { ViolationCodes.ChannelBusy }));
            Assert.That(Check(withOther, Ship("2027-03-01 12:15"), "C", "2027-03-01 12:15"), Is.Empty);
        });
    }

    [TestCase("2027-03-01 10:00", 3, "B", "2027-03-01 16:45")]
    [TestCase("2027-03-01 08:00", 9, "A", "2027-03-01 08:00")]
    public void Suggest_FindsTheFirstSlot(string requested, double hours, string berth, string arrival) =>
        Assert.That(
            _planner.Suggest(Seed, Ship(requested, hours, draught: 6.4m)),
            Is.EqualTo(new Slot(berth, At(arrival))));

    [Test]
    public void Suggest_FindsNothingForAStayBetweenTwoHighWaters() =>
        Assert.That(_planner.Suggest(Seed, Ship("2027-03-01 10:00", hours: 5, draught: 6.4m)), Is.Null);

    [Test]
    public void Suggest_PrefersTheLowestCodeAmongBerthsOfOneLength()
    {
        var state = Seed with { Berths = [new("D", 90, 9, true), new("B", 90, 9, true), new("A", 95, 9, true)] };

        Assert.That(_planner.Suggest(state, Ship("2027-03-01 08:00"))?.BerthCode, Is.EqualTo("B"));
    }

    [TestCase(0, true)]
    [TestCase(1, false)]
    public void Suggest_TriesUpToAndIncluding48Hours(int minutesTooLate, bool isFound)
    {
        // The harbour opens again for an arrival exactly 48 hours after the request.
        var opens = At("2027-03-03 07:00").AddMinutes(minutesTooLate);
        var state = Seed with { Closures = [new(At("2027-02-01 00:00"), opens, "Ice")] };

        var slot = _planner.Suggest(state, Ship("2027-03-01 08:00"));

        Assert.That(slot, Is.EqualTo(isFound ? new Slot("B", At("2027-03-03 08:00")) : null));
    }

    [Test]
    public void Suggest_EndsAtTheLastPossibleDate() =>
        Assert.That(_planner.Suggest(Seed, Ship("2027-03-01 08:00") with { RequestedArrival = DateTimeOffset.MaxValue }), Is.Null);

    private IReadOnlyList<string> Check(HarbourState state, Visit visit, string berth, string arrival) =>
        _planner.Check(state, visit, berth, At(arrival));
}
