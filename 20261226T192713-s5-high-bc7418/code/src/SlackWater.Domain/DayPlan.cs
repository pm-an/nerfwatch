namespace SlackWater.Domain;

/// <summary>A slot and a berth for each candidate call.</summary>
internal sealed class DayPlan(int callCount)
{
    public const int LeftOut = -1;

    public int[] Slots { get; } = [.. Enumerable.Repeat(LeftOut, callCount)];

    public int[] Berths { get; } = new int[callCount];

    public long Cost { get; set; } = long.MaxValue;

    public void Place(int call, int slot, int berth)
    {
        Slots[call] = slot;
        Berths[call] = berth;
    }

    public void CopyFrom(DayPlan other)
    {
        other.Slots.CopyTo(Slots, 0);
        other.Berths.CopyTo(Berths, 0);
        Cost = other.Cost;
    }
}
