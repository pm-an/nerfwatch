namespace SlackWater.Domain;

/// <summary>The arrivals the harbour considers for a requested arrival.</summary>
internal static class ArrivalSteps
{
    public static readonly TimeSpan Size = TimeSpan.FromMinutes(5);

    public static readonly int Count = (int)(TimeSpan.FromHours(48) / Size) + 1;

    public static DateTimeOffset At(DateTimeOffset requested, int step) => requested.Shift(Size * step);
}
