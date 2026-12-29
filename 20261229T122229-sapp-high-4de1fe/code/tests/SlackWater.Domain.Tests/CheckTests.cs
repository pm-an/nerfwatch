using NUnit.Framework;
using SlackWater.Domain;
using static SlackWater.Domain.Tests.Harbours;

namespace SlackWater.Domain.Tests;

public sealed class CheckTests
{
    private readonly VisitPlanner _planner = new();

    private IReadOnlyList<string> Check(HarbourState state, Visit visit, string berth, string arrival) =>
        _planner.Check(state, visit, berth, At(arrival));

    private static PlannedStay Stay(string berth, string arrival, double hours) =>
        new(Guid.NewGuid(), berth, At(arrival), TimeSpan.FromHours(hours));

    [Test]
    public void Accepts_a_plan_the_water_allows()
    {
        Assert.That(Check(Seed(), Visit("2027-03-01 10:00", 3), "B", "2027-03-01 16:45"), Is.Empty);
    }

    [Test]
    public void Reports_every_broken_rule()
    {
        var visit = Visit("2027-03-01 10:00", 3, length: 100, draught: 8, power: true);

        Assert.That(Check(Seed(), visit, "B", "2027-03-01 12:45"), Is.EquivalentTo(new[]
        {
            ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
        }));
    }

    [TestCase(81.8, true)]
    [TestCase(81.9, false)]
    public void Wants_a_tenth_of_spare_length(double length, bool fits)
    {
        var visit = Visit("2027-03-01 06:00", 1, length: (decimal)length, draught: 3);

        Assert.That(Check(Seed(), visit, "B", "2027-03-01 06:00"), fits ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.BerthLength }));
    }

    [Test]
    public void Leaves_depth_unjudged_when_the_tide_is_unknown()
    {
        var visit = Visit("2027-03-04 02:00", 3, draught: 12);

        Assert.That(Check(Seed(), visit, "B", "2027-03-04 02:00"), Is.EqualTo(new[] { ViolationCodes.TideUnknown }));
    }

    [TestCase("2027-03-01 09:30", true)]
    [TestCase("2027-03-01 09:29", false)]
    public void Wants_the_turnaround_between_stays_at_a_berth(string arrival, bool allowed)
    {
        var state = Seed(Stay("C", "2027-03-01 06:00", 3));
        var visit = Visit("2027-03-01 06:00", 1, draught: 3);

        var broken = Check(state, visit, "C", arrival);

        Assert.That(broken.Contains(ViolationCodes.BerthOccupied), Is.EqualTo(!allowed));
    }

    [TestCase("2027-03-01 07:00", false)]
    [TestCase("2027-03-01 06:59", true)]
    public void Lets_a_transit_start_the_moment_another_ends(string arrival, bool busy)
    {
        var state = Seed(Stay("C", "2027-03-01 06:00", 8));
        var visit = Visit("2027-03-01 06:00", 2, draught: 3);

        var broken = Check(state, visit, "A", arrival);

        Assert.That(broken.Contains(ViolationCodes.ChannelBusy), Is.EqualTo(busy));
    }

    [Test]
    public void Is_never_in_conflict_with_its_own_earlier_plan()
    {
        var visit = Visit("2027-03-01 16:45", 3);
        var state = Seed(new PlannedStay(visit.CallId, "B", At("2027-03-01 16:45"), visit.Stay));

        Assert.That(Check(state, visit, "B", "2027-03-01 16:45"), Is.Empty);
    }

    [TestCase("2027-03-01 06:00", "2027-03-01 07:00", false)]
    [TestCase("2027-03-01 05:59", "2027-03-01 06:01", true)]
    [TestCase("2027-03-01 09:00", "2027-03-01 09:01", true)]
    public void Closes_the_channel_but_not_the_stay(string from, string to, bool closed)
    {
        // Transits run 05:00 to 06:00 and 09:00 to 10:00.
        var state = Seed() with { Closures = [new(At(from), At(to), "Survey")] };

        var broken = Check(state, Visit("2027-03-01 06:00", 3, draught: 3), "B", "2027-03-01 06:00");

        Assert.That(broken.Contains(ViolationCodes.HarbourClosed), Is.EqualTo(closed));
    }

    [TestCase("2027-03-01 05:59", false)]
    [TestCase("2027-03-01 06:00", true)]
    public void Uses_the_rules_in_force_at_the_arrival(string arrival, bool tooShallow)
    {
        var stricter = SeedRules with { ValidFrom = At("2027-03-01 06:00"), UnderKeelClearance = 4.0m };
        var state = Seed() with { Rules = [stricter, SeedRules] };

        var broken = Check(state, Visit("2027-03-01 06:00", 1, draught: 6), "C", arrival);

        Assert.That(broken.Contains(ViolationCodes.ChannelDepth), Is.EqualTo(tooShallow));
    }

    [Test]
    public void Judges_another_ships_transits_by_its_own_rules()
    {
        var longTransit = SeedRules with { ValidFrom = At("2027-03-01 08:00"), Transit = TimeSpan.FromHours(2) };
        var state = Seed(Stay("C", "2027-03-01 09:00", 8)) with { Rules = [SeedRules, longTransit] };

        var broken = Check(state, Visit("2027-03-01 07:30", 1, draught: 3), "A", "2027-03-01 05:30");

        // Its inbound transit starts at 07:00, after ours in the stay's last hour ends at 07:30.
        Assert.That(broken, Is.EqualTo(new[] { ViolationCodes.ChannelBusy }));
    }
}
