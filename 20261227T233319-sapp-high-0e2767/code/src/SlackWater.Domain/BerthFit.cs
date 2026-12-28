namespace SlackWater.Domain;

internal static class BerthFit
{
    private const decimal LengthFactor = 1.1m;

    // Dividing the berth instead of multiplying the vessel keeps every vessel length within the range of a decimal.
    public static bool IsLongEnough(Berth berth, Visit visit) => berth.Length / LengthFactor >= visit.VesselLength;

    public static bool HasPowerFor(Berth berth, Visit visit) => berth.HasShorePower || !visit.NeedsShorePower;
}
