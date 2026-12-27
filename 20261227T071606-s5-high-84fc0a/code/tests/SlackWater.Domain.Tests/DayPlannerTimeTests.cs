using System.Diagnostics;
using NUnit.Framework;

namespace SlackWater.Domain.Tests;

[NonParallelizable]
public sealed class DayPlannerTimeTests
{
    [Test]
    public void The_largest_harbour_stays_within_the_processor_time_limit()
    {
        var (state, calls) = Harbours.Busy(5, 6, 40);
        using var process = Process.GetCurrentProcess();
        var before = process.TotalProcessorTime;

        new DayPlanner().Plan(state, calls);

        process.Refresh();
        Assert.That(process.TotalProcessorTime - before, Is.LessThan(TimeSpan.FromSeconds(10)));
    }
}
