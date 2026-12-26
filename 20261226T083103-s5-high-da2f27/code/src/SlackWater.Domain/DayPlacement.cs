namespace SlackWater.Domain;

/// <summary>A berth by index and an arrival in steps after the requested one.</summary>
internal readonly record struct DayPlacement(int Berth, int Step)
{
    public static readonly DayPlacement LeftOut = new(-1, -1);

    public bool IsPlanned => Step >= 0;
}
