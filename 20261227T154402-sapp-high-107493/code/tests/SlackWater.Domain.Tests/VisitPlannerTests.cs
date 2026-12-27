using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public class VisitPlannerTests
{
    private readonly VisitPlanner planner = new();

    [TestCase("03-01T06:30", 4.400)]
    [TestCase("03-01T08:00", 3.912)]
    [TestCase("03-01T09:40", 2.562)]
    [TestCase("03-01T00:20", 0.600)]
    [TestCase("03-04T02:35", 0.900)]
    public void Tide_height_follows_the_cosine_between_points(string at, decimal expected) =>
        Assert.That(planner.TideHeight(Seed.Tides, Seed.At(at)), Is.EqualTo(expected));

    [TestCase("03-01T00:19")]
    [TestCase("03-04T02:36")]
    public void Tide_height_is_unknown_outside_the_points(string at) =>
        Assert.That(planner.TideHeight(Seed.Tides, Seed.At(at)), Is.Null);

    [TestCase("03-01T10:00", 3, "B", "03-01T16:45")]
    [TestCase("03-01T08:00", 9, "A", "03-01T08:00")]
    public void Suggests_the_first_slot_of_the_worked_examples(string requested, int hours, string berth, string arrival) =>
        Assert.That(
            planner.Suggest(Seed.State(), Seed.Visit(requested, hours)),
            Is.EqualTo(new Slot(berth, Seed.At(arrival))));

    [Test]
    public void Suggests_nothing_when_no_high_water_fits_the_stay() =>
        Assert.That(planner.Suggest(Seed.State(), Seed.Visit("03-01T10:00", 5)), Is.Null);

    [Test]
    public void Suggests_the_shortest_berth_and_then_the_lowest_code()
    {
        Berth[] berths = [new("Z", 100, 9, false), new("Y", 100, 9, false), new("A", 150, 9, false)];
        var state = Seed.State() with { Berths = berths };

        var slot = planner.Suggest(state, Seed.Visit("03-01T06:00", 2, draught: 3));

        Assert.That(slot?.BerthCode, Is.EqualTo("Y"));
    }

    [TestCase(48, true)]
    [TestCase(48.1, false)]
    public void Suggestion_looks_48_hours_ahead_both_ends_included(double hoursClosed, bool found)
    {
        var requested = Seed.At("03-01T06:00");
        var closure = new Closure(requested.AddDays(-1), requested.AddHours(hoursClosed - 1), "Works");
        var state = Seed.State() with { Closures = [closure] };

        var slot = planner.Suggest(state, Seed.Visit("03-01T06:00", 2, draught: 2));

        Assert.That(slot is not null, Is.EqualTo(found));
    }

    [Test]
    public void Reports_every_broken_rule_at_once()
    {
        var visit = Seed.Visit("03-01T12:45", 2, length: 85, draught: 8, power: true);
        var other = Seed.Stay("B", "03-01T12:45", 2);
        var state = Seed.State(other) with
        {
            Closures = [new Closure(Seed.At("03-01T12:00"), Seed.At("03-01T13:00"), "Fog")],
        };

        var broken = planner.Check(state, visit, "B", visit.RequestedArrival);

        Assert.That(broken, Is.EquivalentTo(new[]
        {
            ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth,
            ViolationCodes.BerthDepth, ViolationCodes.BerthOccupied, ViolationCodes.ChannelBusy,
            ViolationCodes.HarbourClosed,
        }));
    }

    [Test]
    public void Skips_the_depth_rules_when_the_tide_is_unknown()
    {
        var visit = Seed.Visit("03-01T00:30", 2, draught: 30);

        var broken = planner.Check(Seed.State(), visit, "A", visit.RequestedArrival);

        Assert.That(broken, Is.EqualTo(new[] { ViolationCodes.TideUnknown }));
    }

    [TestCase(88, false)]
    [TestCase(81.82, true)]
    public void A_berth_is_at_least_a_tenth_longer_than_the_ship(decimal berthLength, bool fitsEightyMetres)
    {
        var state = Seed.State() with { Berths = [new Berth("A", berthLength, 9, false)] };
        var visit = Seed.Visit("03-01T06:00", 2, length: fitsEightyMetres ? 74.3m : 80.01m, draught: 2);

        var broken = planner.Check(state, visit, "A", visit.RequestedArrival);

        Assert.That(broken, fitsEightyMetres ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.BerthLength }));
    }

    [TestCase(30, false)]
    [TestCase(29, true)]
    public void Stays_at_one_berth_are_a_turnaround_apart(int gapMinutes, bool occupied)
    {
        var earlier = Seed.Stay("A", "03-01T03:00", 2);
        var rules = Seed.Rules with { Transit = TimeSpan.FromMinutes(5) };
        var state = Seed.State(earlier) with { Rules = [rules] };
        var visit = Seed.Visit("03-01T05:00", 2, draught: 2);

        var broken = planner.Check(state, visit, "A", visit.RequestedArrival.AddMinutes(gapMinutes));

        Assert.That(broken.Contains(ViolationCodes.BerthOccupied), Is.EqualTo(occupied));
    }

    [TestCase("03-01T08:00", false)]
    [TestCase("03-01T07:55", true)]
    public void A_transit_may_start_the_moment_another_ends(string arrival, bool busy)
    {
        var state = Seed.State(Seed.Stay("C", "03-01T07:00", 5));
        var visit = Seed.Visit("03-01T06:00", 2, draught: 2);

        var broken = planner.Check(state, visit, "A", Seed.At(arrival));

        Assert.That(broken.Contains(ViolationCodes.ChannelBusy), Is.EqualTo(busy));
    }

    [TestCase("03-01T07:59", "03-01T09:00", true)]
    [TestCase("03-01T08:00", "03-01T09:00", false)]
    [TestCase("03-01T06:00", "03-01T07:00", false)]
    [TestCase("03-01T12:59", "03-01T13:30", true)]
    [TestCase("03-01T13:00", "03-01T14:00", false)]
    public void A_closure_blocks_only_the_transits(string from, string to, bool closed)
    {
        // The transits run from 07:00 to 08:00 and from 12:00 to 13:00.
        var state = Seed.State() with { Closures = [new Closure(Seed.At(from), Seed.At(to), "Works")] };
        var visit = Seed.Visit("03-01T08:00", 4, draught: 2);

        var broken = planner.Check(state, visit, "A", visit.RequestedArrival);

        Assert.That(broken.Contains(ViolationCodes.HarbourClosed), Is.EqualTo(closed));
    }

    [Test]
    public void A_ship_is_not_in_conflict_with_its_own_plan()
    {
        var visit = Seed.Visit("03-01T06:00", 2, draught: 2);
        var own = new PlannedStay(visit.CallId, "A", visit.RequestedArrival, visit.Stay);

        Assert.That(planner.Check(Seed.State(own), visit, "A", visit.RequestedArrival), Is.Empty);
    }

    [TestCase("03-01T05:55", false)]
    [TestCase("03-01T06:00", true)]
    public void Rules_in_force_are_those_of_the_planned_arrival(string arrival, bool tooShallow)
    {
        var deeperClearance = Seed.Rules with { ValidFrom = Seed.At("03-01T06:00"), UnderKeelClearance = 8 };
        var state = Seed.State() with { Rules = [deeperClearance, Seed.Rules] };
        var visit = Seed.Visit("03-01T05:00", 2, draught: 2);

        var broken = planner.Check(state, visit, "C", Seed.At(arrival));

        Assert.That(broken.Contains(ViolationCodes.ChannelDepth), Is.EqualTo(tooShallow));
    }

    [Test]
    public void Depth_is_compared_at_the_lowest_water_inside_the_stay()
    {
        // High water on both ends, low water of 0.8 m at 12:45 in between: 6.5 + 0.8 - 0.3 = 7.0.
        var deep = Seed.Visit("03-01T06:30", 12, draught: 7.001m);
        var shallow = deep with { Draught = 7.0m };

        Assert.Multiple(() =>
        {
            Assert.That(
                planner.Check(Seed.State(), deep, "A", deep.RequestedArrival),
                Does.Contain(ViolationCodes.BerthDepth));
            Assert.That(
                planner.Check(Seed.State(), shallow, "A", shallow.RequestedArrival),
                Does.Not.Contain(ViolationCodes.BerthDepth));
        });
    }

    [TestCase(1)]
    [TestCase(9999)]
    public void Dates_at_the_ends_of_the_calendar_have_no_tide_but_do_no_harm(int year)
    {
        var moment = year == 1 ? DateTimeOffset.MinValue : DateTimeOffset.MaxValue;
        var visit = Seed.Visit("03-01T06:00", 2) with { RequestedArrival = moment, Draught = decimal.MaxValue };

        Assert.Multiple(() =>
        {
            Assert.That(planner.Suggest(Seed.State(), visit), Is.Null);
            Assert.That(planner.Check(Seed.State(), visit, "A", moment), Does.Contain(ViolationCodes.TideUnknown));
            Assert.That(new DayPlanner().Plan(Seed.State(), [new DayCall(visit, 1)]), Is.Empty);
        });
    }
}
