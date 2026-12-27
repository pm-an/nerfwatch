using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class CheckTests
{
    private readonly VisitPlanner planner = new();

    private IReadOnlyList<string> Check(HarbourState state, Visit visit, string berth, string arrival) =>
        planner.Check(state, visit, berth, Seed.At(arrival));

    [Test]
    public void A_visit_around_high_water_breaks_nothing() =>
        Assert.That(Check(Seed.State(), Seed.Ship("2027-03-01 06:00", 3, draught: 4m), "C", "2027-03-01 06:00"), Is.Empty);

    [Test]
    public void Every_broken_rule_is_reported()
    {
        var state = Seed.State(Seed.Stay("B", "2027-03-01 12:00", 3)) with
        {
            Closures = [new Closure(Seed.At("2027-03-01 11:00"), Seed.At("2027-03-01 12:00"), "Survey")],
        };
        var visit = Seed.Ship("2027-03-01 12:00", 3, draught: 7m, length: 100m, power: true);

        Assert.That(Check(state, visit, "B", "2027-03-01 12:00"), Is.EqualTo(new[]
        {
            ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
            ViolationCodes.BerthOccupied, ViolationCodes.ChannelBusy, ViolationCodes.HarbourClosed,
        }));
    }

    [Test]
    public void Depth_is_not_judged_when_the_tide_is_unknown() =>
        Assert.That(
            Check(Seed.State(), Seed.Ship("2027-03-01 01:00", 3, draught: 20m), "C", "2027-03-01 01:00"),
            Is.EqualTo(new[] { ViolationCodes.TideUnknown }));

    [TestCase(90.0, 99.0, false)]
    [TestCase(90.1, 99.0, true)]
    public void A_berth_is_a_tenth_longer_than_its_ship(double ship, double berth, bool tooShort)
    {
        var state = Seed.State() with { Berths = [new Berth("X", (decimal)berth, 9m, false)] };
        var visit = Seed.Ship("2027-03-01 06:00", 3, length: (decimal)ship);

        Assert.That(Check(state, visit, "X", "2027-03-01 06:00").Contains(ViolationCodes.BerthLength), Is.EqualTo(tooShort));
    }

    [TestCase("2027-03-01 10:30", false)]
    [TestCase("2027-03-01 10:29", true)]
    public void Turnaround_separates_stays_at_one_berth(string arrival, bool occupied)
    {
        var state = Seed.State(Seed.Stay("C", "2027-03-01 07:00", 3));

        var broken = Check(state, Seed.Ship(arrival, 3), "C", arrival);

        Assert.That(broken.Contains(ViolationCodes.BerthOccupied), Is.EqualTo(occupied));
    }

    [TestCase("2027-03-01 08:00", false)]
    [TestCase("2027-03-01 07:59", true)]
    public void A_transit_may_start_the_moment_another_ends(string arrival, bool busy)
    {
        var state = Seed.State(Seed.Stay("A", "2027-03-01 07:00", 8));

        var broken = Check(state, Seed.Ship(arrival, 3), "C", arrival);

        Assert.That(broken.Contains(ViolationCodes.ChannelBusy), Is.EqualTo(busy));
    }

    [TestCase("2027-03-01 09:00", "2027-03-01 10:00", true)]
    [TestCase("2027-03-01 10:00", "2027-03-01 11:00", false)]
    [TestCase("2027-03-01 04:00", "2027-03-01 05:00", false)]
    public void Closures_include_their_start_and_exclude_their_end(string from, string to, bool closed)
    {
        var state = Seed.State() with { Closures = [new Closure(Seed.At(from), Seed.At(to), "Survey")] };

        // Transits run from 05:00 to 06:00 and from 09:00 to 10:00.
        var broken = Check(state, Seed.Ship("2027-03-01 06:00", 3), "C", "2027-03-01 06:00");

        Assert.That(broken.Contains(ViolationCodes.HarbourClosed), Is.EqualTo(closed));
    }

    [Test]
    public void A_ship_is_not_in_conflict_with_its_own_plan()
    {
        var state = Seed.State(Seed.Stay("C", "2027-03-01 06:00", 3, id: 1));

        Assert.That(Check(state, Seed.Ship("2027-03-01 06:30", 3, id: 1), "C", "2027-03-01 06:30"), Is.Empty);
    }

    [TestCase("2027-03-01 06:00", false)]
    [TestCase("2027-03-02 06:00", true)]
    public void The_rules_valid_at_the_arrival_apply(string arrival, bool tooShallow)
    {
        var later = Seed.Rules with { ValidFrom = Seed.At("2027-03-02 00:00"), ChannelDepth = 0.5m };
        var state = Seed.State() with { Rules = [later, Seed.Rules] };

        var broken = Check(state, Seed.Ship(arrival, 3), "C", arrival);

        Assert.That(broken.Contains(ViolationCodes.ChannelDepth), Is.EqualTo(tooShallow));
    }

    [Test]
    public void Absurd_values_are_judged_without_overflowing()
    {
        var visit = new Visit(Seed.Id(1), decimal.MaxValue, decimal.MaxValue, false, DateTimeOffset.MaxValue, TimeSpan.FromDays(14));

        Assert.That(planner.Check(Seed.State(), visit, "A", DateTimeOffset.MaxValue), Does.Contain(ViolationCodes.BerthLength));
        Assert.That(planner.Check(Seed.State(), visit, "A", DateTimeOffset.MinValue), Does.Contain(ViolationCodes.TideUnknown));
        Assert.That(planner.Suggest(Seed.State(), visit), Is.Null);
    }
}
