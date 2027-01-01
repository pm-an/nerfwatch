using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class SuggestTests
{
    private readonly VisitPlanner planner = new();

    [TestCase("2027-03-01 10:00", 3, "B", "2027-03-01 16:45")]
    [TestCase("2027-03-01 08:00", 9, "A", "2027-03-01 08:00")]
    public void Suggests_the_worked_examples(string requested, int hours, string berth, string arrival) =>
        Assert.That(
            planner.Suggest(Seed.State(), Seed.Visit(requested, hours)), Is.EqualTo(new Slot(berth, Seed.At(arrival))));

    [Test]
    public void Says_when_no_slot_fits() =>
        Assert.That(planner.Suggest(Seed.State(), Seed.Visit("2027-03-01 10:00", 5)), Is.Null);

    [Test]
    public void Looks_up_to_and_including_48_hours_ahead()
    {
        var visit = Seed.Visit("2027-03-01 06:00", 1, draught: 3m);
        var closedUntilTheLastStep = Seed.State() with
        {
            Closures = [new Closure(Seed.At("2027-03-01 00:00"), Seed.At("2027-03-03 05:00"), "Storm")],
        };

        Assert.That(
            planner.Suggest(closedUntilTheLastStep, visit)?.Arrival, Is.EqualTo(Seed.At("2027-03-03 06:00")));
    }
}
