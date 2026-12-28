namespace SlackWater.Domain;

/// <summary>Whole 5-minute steps from first up to and including last. Empty when last comes before first.</summary>
internal readonly record struct StepRange(int First, int Last)
{
    /// <summary>The steps strictly between two moments, both measured from step 0.</summary>
    public static StepRange Between(TimeSpan after, TimeSpan before) =>
        new(FloorToStep(after) + 1, -FloorToStep(-before) - 1);

    public StepRange From(int step) => new(First + step, Last + step);

    public bool Contains(int step) => First <= step && step <= Last;

    private static int FloorToStep(TimeSpan time)
    {
        var (steps, rest) = Math.DivRem(time.Ticks, ArrivalGrid.Step.Ticks);
        return (int)(rest < 0 ? steps - 1 : steps);
    }
}
