namespace SlackWater.Domain.DayPlanning;

internal static class StepMath
{
    // Two calls may be centuries apart. A number of steps this far outside the window says the same as a larger one.
    private const long Far = int.MaxValue / 4;

    private static readonly long Step = ArrivalWindow.Step.Ticks;

    /// <summary>The first whole number of steps that takes longer than a time.</summary>
    public static int FirstAfter(long time)
    {
        var whole = time / Step;
        return (int)Math.Clamp(time < 0 && whole * Step != time ? whole : whole + 1, -Far, Far);
    }

    /// <summary>The last whole number of steps that takes less than a time.</summary>
    public static int LastBefore(long time) => -FirstAfter(-time);
}
