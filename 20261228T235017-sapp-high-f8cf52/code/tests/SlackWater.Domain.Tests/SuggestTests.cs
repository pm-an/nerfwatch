using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class SuggestTests
{
    private readonly VisitPlanner _planner = new();

    [TestCase("2027-03-01 10:00", 3, "B", "2027-03-01 16:45")]
    [TestCase("2027-03-01 08:00", 9, "A", "2027-03-01 08:00")]
    public void FindsTheWorkedExamples(string requested, int hours, string berth, string arrival) =>
        Assert.That(
            _planner.Suggest(Seed.State, Seed.Visit(requested, hours, draught: 6.4m)),
            Is.EqualTo(new Slot(berth, Seed.At(arrival))));

    [Test]
    public void SaysWhenNothingFits() =>
        Assert.That(_planner.Suggest(Seed.State, Seed.Visit("2027-03-01 10:00", 5, draught: 6.4m)), Is.Null);

    [Test]
    public void TriesTheArrivalExactlyTwoDaysLater()
    {
        var closed = new Closure(Seed.At("2027-03-01 00:00"), Seed.At("2027-03-03 05:00"), "Ice");
        var state = Seed.State with { Closures = [closed] };

        Assert.That(
            _planner.Suggest(state, Seed.Visit("2027-03-01 06:00"))?.Arrival,
            Is.EqualTo(Seed.At("2027-03-03 06:00")));
    }

    [Test]
    public void TakesTheLowestCodeAmongEquallyShortBerths()
    {
        var state = Seed.State with { Berths = [new Berth("Z", 100, 9, false), new Berth("M", 100, 9, false)] };

        Assert.That(_planner.Suggest(state, Seed.Visit("2027-03-01 06:00"))?.BerthCode, Is.EqualTo("M"));
    }

    [TestCase("0001-01-01 00:00")]
    [TestCase("9999-12-31 23:00")]
    public void SurvivesTheEndsOfTheCalendar(string requested) =>
        Assert.That(_planner.Suggest(Seed.State, Seed.Visit(requested, 336)), Is.Null);
}
