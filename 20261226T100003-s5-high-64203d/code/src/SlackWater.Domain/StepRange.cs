namespace SlackWater.Domain;

/// <summary>Whole steps from <paramref name="First"/> to <paramref name="Last"/>, both included. Empty when the last is before the first.</summary>
internal readonly record struct StepRange(int First, int Last)
{
    /// <summary>The steps strictly between two moments, where step 0 is at <paramref name="origin"/>.</summary>
    public static StepRange Between(DateTimeOffset after, DateTimeOffset before, DateTimeOffset origin, TimeSpan step) =>
        new((int)Math.Floor((after - origin) / step) + 1, (int)Math.Ceiling((before - origin) / step) - 1);
}
