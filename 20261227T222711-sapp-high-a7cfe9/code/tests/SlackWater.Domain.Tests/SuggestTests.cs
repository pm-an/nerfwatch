using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class SuggestTests
{
    private readonly VisitPlanner _planner = new();

    [TestCase("03-01 10:00", 3, "B", "03-01 16:45")]
    [TestCase("03-01 08:00", 9, "A", "03-01 08:00")]
    public void Finds_the_worked_examples(string requested, int hours, string berth, string arrival)
    {
        var slot = _planner.Suggest(Seed.State, Seed.Visit(requested, hours));

        Assert.That(slot, Is.EqualTo(new Slot(berth, Seed.At(arrival))));
    }

    [Test]
    public void Says_when_nothing_fits()
    {
        Assert.That(_planner.Suggest(Seed.State, Seed.Visit("03-01 10:00", 5)), Is.Null);
    }

    [Test]
    public void Survives_a_request_at_the_end_of_time()
    {
        var visit = Seed.Visit("03-01 10:00", 3) with { RequestedArrival = DateTimeOffset.MaxValue };

        Assert.That(_planner.Suggest(Seed.State, visit), Is.Null);
    }
}
