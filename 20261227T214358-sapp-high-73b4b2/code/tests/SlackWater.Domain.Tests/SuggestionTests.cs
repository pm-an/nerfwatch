using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class SuggestionTests
{
    private readonly VisitPlanner planner = new();

    [TestCase("2027-03-01 10:00", 3, "B", "2027-03-01 16:45")]
    [TestCase("2027-03-01 08:00", 9, "A", "2027-03-01 08:00")]
    public void Worked_examples_of_the_specification(string requested, int hours, string berth, string arrival)
    {
        var slot = planner.Suggest(Seed.State(), Seed.Ship(requested, hours, draught: 6.4m));

        Assert.That(slot, Is.EqualTo(new Slot(berth, Seed.At(arrival))));
    }

    [Test]
    public void A_stay_between_high_waters_has_no_slot() =>
        Assert.That(planner.Suggest(Seed.State(), Seed.Ship("2027-03-01 10:00", 5, draught: 6.4m)), Is.Null);

    [Test]
    public void Both_ends_of_the_two_days_are_tried()
    {
        var closed = new Closure(Seed.At("2027-03-01 00:00"), Seed.At("2027-03-03 07:00"), "Works");
        var state = Seed.State() with { Closures = [closed] };

        var slot = planner.Suggest(state, Seed.Ship("2027-03-01 08:00", 3));

        Assert.That(slot, Is.EqualTo(new Slot("B", Seed.At("2027-03-03 08:00"))));
    }
}
