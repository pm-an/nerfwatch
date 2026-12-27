namespace SlackWater.Domain;

/// <summary>The arrivals a ship can be offered: five-minute steps over two days from the requested one.</summary>
public static class ArrivalGrid
{
    public static readonly TimeSpan Step = TimeSpan.FromMinutes(5);

    public static readonly TimeSpan Horizon = TimeSpan.FromHours(48);

    public static readonly int Count = (int)(Horizon / Step) + 1;

    public static DateTimeOffset At(DateTimeOffset requested, int step) => Instants.Add(requested, Step * step);
}
