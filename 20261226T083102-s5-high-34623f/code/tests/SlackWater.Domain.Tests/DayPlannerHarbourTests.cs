using System.Diagnostics;
using NUnit.Framework;

namespace SlackWater.Domain.Tests;

[TestFixture]
[Parallelizable(ParallelScope.All)]
public sealed class DayPlannerHarbourTests
{
    private const long LeftOutMinutes = 4320;
    private static readonly VisitPlanner VisitPlanner = new();

    [TestCase(1, 3, 24)]
    [TestCase(2, 5, 32)]
    public void Every_added_stay_keeps_the_rules_and_the_arrival_steps(int seed, int berths, int calls)
    {
        var harbour = new RandomHarbour(seed, berths, calls);

        var plan = new DayPlanner().Plan(harbour.State, harbour.Calls);

        var state = harbour.State with { PlannedStays = [.. harbour.State.PlannedStays, .. plan] };
        var visits = harbour.Calls.ToDictionary(call => call.Visit.CallId, call => call.Visit);
        Assert.That(plan, Is.Not.Empty);
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        Assert.Multiple(() =>
        {
            foreach (var stay in plan)
            {
                var visit = visits[stay.CallId];
                var delay = stay.Arrival - visit.RequestedArrival;
                Assert.That(VisitPlanner.Check(state, visit, stay.BerthCode, stay.Arrival), Is.Empty);
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(delay.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
            }
        });
    }

    [Test]
    public void Plan_is_much_cheaper_than_placing_calls_one_by_one()
    {
        var harbour = new RandomHarbour(seed: 3, berthCount: 4, callCount: 28);
        var oneByOne = harbour.Calls
            .OrderBy(call => call.Visit.RequestedArrival)
            .Aggregate(harbour.State, (state, call) => RandomHarbour.WithSuggested(state, call.Visit));

        var plan = new DayPlanner().Plan(harbour.State, harbour.Calls);

        Assert.That(Cost(harbour.Calls, plan), Is.LessThan(0.75 * Cost(harbour.Calls, oneByOne.PlannedStays)));
    }

    [Test]
    public void Same_input_gives_the_same_plan()
    {
        var harbour = new RandomHarbour(seed: 4, berthCount: 3, callCount: 18);

        var first = new DayPlanner().Plan(harbour.State, harbour.Calls);
        var second = new DayPlanner().Plan(harbour.State, harbour.Calls);

        Assert.That(second, Is.EqualTo(first));
    }

    [Test]
    [NonParallelizable]
    public void Largest_harbour_takes_less_than_ten_seconds_of_processor_time()
    {
        var harbour = new RandomHarbour(seed: 5, berthCount: 6, callCount: 40);
        using var process = Process.GetCurrentProcess();
        var before = process.TotalProcessorTime;

        new DayPlanner().Plan(harbour.State, harbour.Calls);

        process.Refresh();
        Assert.That(process.TotalProcessorTime - before, Is.LessThan(TimeSpan.FromSeconds(10)));
    }

    private static long Cost(IEnumerable<DayCall> calls, IReadOnlyList<PlannedStay> stays) => calls.Sum(call =>
        call.Priority * (stays.SingleOrDefault(stay => stay.CallId == call.Visit.CallId) is { } stay
            ? (long)(stay.Arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));
}
