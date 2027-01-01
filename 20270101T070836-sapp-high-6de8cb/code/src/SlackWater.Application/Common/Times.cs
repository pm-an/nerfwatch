namespace SlackWater.Application.Common;

public static class Times
{
    // Far enough from the limits of DateTimeOffset that adding stays and transits cannot overflow.
    private static readonly DateTimeOffset Earliest = new(1000, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Latest = new(9000, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static bool IsSupported(DateTimeOffset time) => time >= Earliest && time <= Latest;

    /// <summary>A view may reach past the supported times, so that a visit at either end can still be looked at.</summary>
    public static bool IsViewable(DateTimeOffset time) => time >= Earliest.AddYears(-1) && time <= Latest.AddYears(1);

    /// <summary>UTC in whole microseconds, which is what the database keeps.</summary>
    public static DateTimeOffset ToStored(this DateTimeOffset time) =>
        new(time.UtcTicks - (time.UtcTicks % TimeSpan.TicksPerMicrosecond), TimeSpan.Zero);
}
