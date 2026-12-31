namespace SlackWater.Api.Tests;

/// <summary>A clock that moves one second on every reading.</summary>
internal sealed class MovingClock : TimeProvider
{
    public static readonly DateTimeOffset Start = new(2027, 2, 28, 12, 0, 0, TimeSpan.Zero);

    private long readings;

    public override DateTimeOffset GetUtcNow() => Start.AddSeconds(Interlocked.Increment(ref readings));
}
