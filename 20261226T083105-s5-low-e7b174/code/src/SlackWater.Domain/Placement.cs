namespace SlackWater.Domain;

/// <summary>Where a call lies: a berth index and a number of search steps after the requested arrival.</summary>
internal readonly record struct Placement(int Berth, int Step)
{
    public static readonly Placement LeftOut = new(-1, CallOptions.StepCount);

    public bool IsPlanned => Berth >= 0;
}
