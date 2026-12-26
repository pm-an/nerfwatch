using System.Diagnostics;
using NUnit.Framework;

namespace SlackWater.Domain.Tests;

[TestFixture]
[NonParallelizable]
public sealed class DayPlannerTimeTests
{
    [Test]
    public void Largest_harbour_takes_at_most_10_seconds_of_processor_time()
    {
        var (state, calls) = new HarbourGenerator(5).Create(berthCount: 6, callCount: 40);
        using var process = Process.GetCurrentProcess();
        var before = process.TotalProcessorTime;

        new DayPlanner().Plan(state, calls);

        process.Refresh();
        Assert.That(process.TotalProcessorTime - before, Is.LessThan(TimeSpan.FromSeconds(10)));
    }
}
