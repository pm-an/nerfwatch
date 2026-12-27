using static SlackWater.Domain.Tests.Harbours;

namespace SlackWater.Domain.Tests;

public sealed class VisitCheckTests
{
    private readonly VisitPlanner _planner = new();

    [Test]
    public void Accepts_a_visit_that_keeps_every_rule() =>
        Assert.That(Check(Seed, Visit("2027-03-01 10:00"), "B", "2027-03-01 16:45"), Is.Empty);

    [TestCase("2027-03-01 01:20", 1, "A", ExpectedResult = true, TestName = "Inbound transit starts at the first point")]
    [TestCase("2027-03-01 01:15", 1, "A", ExpectedResult = false, TestName = "Inbound transit starts before the first point")]
    [TestCase("2027-03-04 00:35", 1, "A", ExpectedResult = true, TestName = "Outbound transit ends at the last point")]
    [TestCase("2027-03-04 00:40", 1, "A", ExpectedResult = false, TestName = "Outbound transit ends after the last point")]
    public bool Tide_must_cover_both_transits(string arrival, double hours, string berth) =>
        !Check(Seed, Visit(arrival, hours, draught: 3), berth, arrival).Contains(ViolationCodes.TideUnknown);

    [Test]
    public void Depth_is_not_judged_when_the_tide_is_unknown() =>
        Assert.That(
            Check(Seed, Visit("2027-04-01 00:00", draught: 50), "A", "2027-04-01 00:00"),
            Is.EqualTo(new[] { ViolationCodes.TideUnknown }));

    [TestCase(100.0, true)]
    [TestCase(109.0, true)]
    [TestCase(109.1, false)]
    public void Berth_is_a_tenth_longer_than_the_vessel(decimal length, bool fits)
    {
        var harbour = Seed with { Berths = [A with { Length = 119.9m }] };

        var codes = Check(harbour, Visit("2027-03-01 06:30", draught: 3, length: length), "A", "2027-03-01 06:30");

        Assert.That(codes, fits ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.BerthLength }));
    }

    [Test]
    public void Absurd_sizes_break_rules_instead_of_the_planner()
    {
        var giant = Visit("2027-03-01 08:00", length: decimal.MaxValue, draught: decimal.MaxValue);

        Assert.That(
            Check(Seed, giant, "A", "2027-03-01 08:00"),
            Is.EquivalentTo(new[] { ViolationCodes.BerthLength, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth }));
    }

    [TestCase("B", false)]
    [TestCase("A", true)]
    public void Shore_power_is_needed_only_by_ships_that_ask_for_it(string berth, bool fits)
    {
        Assert.That(Check(Seed, Visit("2027-03-01 08:00", 2, 4, power: true), berth, "2027-03-01 08:00").Count == 0, Is.EqualTo(fits));
        Assert.That(Check(Seed, Visit("2027-03-01 08:00", 2, 4), berth, "2027-03-01 08:00"), Is.Empty);
    }

    [Test]
    public void Channel_must_be_deep_enough_in_both_transits()
    {
        var lateOut = Check(Seed, Visit("2027-03-01 08:00", 5), "A", "2027-03-01 08:00");
        var earlyIn = Check(Seed, Visit("2027-03-01 03:00", 5), "A", "2027-03-01 03:00");

        Assert.That(lateOut, Is.EqualTo(new[] { ViolationCodes.ChannelDepth }));
        Assert.That(earlyIn, Is.EqualTo(new[] { ViolationCodes.ChannelDepth }));
    }

    [Test]
    public void Low_water_inside_a_transit_counts()
    {
        var harbour = Seed with { Rules = [Rules with { Transit = TimeSpan.FromHours(6) }], Berths = [C] };

        var codes = Check(harbour, Visit("2027-03-01 15:45", 1, 5.5m), "C", "2027-03-01 15:45");

        Assert.That(codes, Is.EqualTo(new[] { ViolationCodes.ChannelDepth }));
    }

    [Test]
    public void Berth_must_be_deep_enough_at_low_water_during_the_stay()
    {
        var overLowWater = Visit("2027-03-01 08:00", 9);

        Assert.That(Check(Seed, overLowWater, "B", "2027-03-01 08:00"), Is.EqualTo(new[] { ViolationCodes.BerthDepth }));
        Assert.That(Check(Seed, overLowWater, "A", "2027-03-01 08:00"), Is.Empty);
    }

    [TestCase("2027-03-01 12:30", true)]
    [TestCase("2027-03-01 12:25", false)]
    [TestCase("2027-03-01 05:30", true)]
    [TestCase("2027-03-01 05:35", false)]
    public void Turnaround_separates_stays_at_one_berth(string arrival, bool fits)
    {
        var quickTransits = Rules with { Transit = TimeSpan.FromMinutes(1) };
        var harbour = Seed with { Rules = [quickTransits], PlannedStays = [Stay("C", "2027-03-01 08:00", 4)] };

        var codes = Check(harbour, Visit(arrival, 2, 3), "C", arrival);

        Assert.That(codes, fits ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.BerthOccupied }));
    }

    [TestCase("2027-03-01 09:00", true, TestName = "A transit starts when another ends")]
    [TestCase("2027-03-01 08:55", false, TestName = "Two ships come in together")]
    [TestCase("2027-03-01 13:00", true, TestName = "A ship comes in when another has gone out")]
    [TestCase("2027-03-01 12:55", false, TestName = "A ship comes in while another goes out")]
    public void Channel_takes_one_transit_at_a_time(string arrival, bool fits)
    {
        var harbour = Seed with { PlannedStays = [Stay("A", "2027-03-01 08:00", 3)] };

        var codes = Check(harbour, Visit(arrival, 5, 3), "C", arrival);

        Assert.That(codes, fits ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.ChannelBusy }));
    }

    [TestCase("2027-03-01 07:00", "2027-03-01 07:05", true, TestName = "Closure during the inbound transit")]
    [TestCase("2027-03-01 06:00", "2027-03-01 07:00", false, TestName = "Closure ends when the transit starts")]
    [TestCase("2027-03-01 08:00", "2027-03-01 11:00", false, TestName = "Closure during the stay")]
    [TestCase("2027-03-01 11:55", "2027-03-01 15:00", true, TestName = "Closure during the outbound transit")]
    [TestCase("2027-03-01 12:00", "2027-03-01 15:00", false, TestName = "Closure starts when the transit ends")]
    public void Closures_stop_transits_only(string from, string to, bool stops)
    {
        var harbour = Seed with { Closures = [new Closure(Utc(from), Utc(to), "Dredging")] };

        var codes = Check(harbour, Visit("2027-03-01 08:00", 3, 3), "A", "2027-03-01 08:00");

        Assert.That(codes, stops ? Is.EqualTo(new[] { ViolationCodes.HarbourClosed }) : Is.Empty);
    }

    [Test]
    public void Ship_is_not_in_conflict_with_its_own_plan()
    {
        var visit = Visit("2027-03-01 08:00", 3, 3);
        var harbour = Seed with { PlannedStays = [new PlannedStay(visit.CallId, "A", visit.RequestedArrival, visit.Stay)] };

        Assert.That(Check(harbour, visit, "A", "2027-03-01 08:05"), Is.Empty);
    }

    [Test]
    public void Rules_change_for_arrivals_from_their_start()
    {
        var shallow = Rules with { ValidFrom = Utc("2027-03-01 08:00"), ChannelDepth = 1 };
        var harbour = Seed with { Rules = [shallow, Rules] };

        Assert.That(Check(harbour, Visit("2027-03-01 07:55", 0.5), "A", "2027-03-01 07:55"), Is.Empty);
        Assert.That(Check(harbour, Visit("2027-03-01 08:00", 0.5), "A", "2027-03-01 08:00"), Is.EqualTo(new[] { ViolationCodes.ChannelDepth }));
    }

    [Test]
    public void Other_ships_use_the_rules_of_their_own_arrival()
    {
        var slow = Rules with { ValidFrom = Utc("2027-03-01 09:00"), Transit = TimeSpan.FromHours(3) };
        var harbour = Seed with { Rules = [Rules, slow], PlannedStays = [Stay("A", "2027-03-01 13:00", 3)] };

        var codes = Check(harbour, Visit("2027-03-01 08:00", 2, 3), "C", "2027-03-01 08:00");

        Assert.That(codes, Is.EqualTo(new[] { ViolationCodes.ChannelBusy }));
    }

    [Test]
    public void Every_broken_rule_is_reported_once()
    {
        var harbour = Seed with
        {
            PlannedStays = [Stay("B", "2027-03-01 12:00", 3), Stay("B", "2027-03-01 12:00", 3)],
            Closures = [new Closure(Utc("2027-03-01 00:00"), Utc("2027-03-02 00:00"), "Storm")],
        };

        var codes = Check(harbour, Visit("2027-03-01 12:00", 3, 7, 150, power: true), "B", "2027-03-01 12:00");

        Assert.That(
            codes,
            Is.EquivalentTo(new[]
            {
                ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
                ViolationCodes.BerthOccupied, ViolationCodes.ChannelBusy, ViolationCodes.HarbourClosed,
            }));
    }

    [Test]
    public void Berth_must_exist() =>
        Assert.That(() => Check(Seed, Visit("2027-03-01 08:00"), "Z", "2027-03-01 08:00"), Throws.ArgumentException);

    private IReadOnlyList<string> Check(HarbourState harbour, Visit visit, string berth, string arrival) =>
        _planner.Check(harbour, visit, berth, Utc(arrival));
}
