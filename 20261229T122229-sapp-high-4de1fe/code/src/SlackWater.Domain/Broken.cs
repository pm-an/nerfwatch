namespace SlackWater.Domain;

[Flags]
internal enum Broken
{
    None = 0,
    TideUnknown = 1,
    BerthLength = 2,
    BerthPower = 4,
    ChannelDepth = 8,
    BerthDepth = 16,
    BerthOccupied = 32,
    ChannelBusy = 64,
    HarbourClosed = 128,
}

internal static class BrokenCodes
{
    private static readonly (Broken Rule, string Code)[] All =
    [
        (Broken.TideUnknown, ViolationCodes.TideUnknown),
        (Broken.BerthLength, ViolationCodes.BerthLength),
        (Broken.BerthPower, ViolationCodes.BerthPower),
        (Broken.ChannelDepth, ViolationCodes.ChannelDepth),
        (Broken.BerthDepth, ViolationCodes.BerthDepth),
        (Broken.BerthOccupied, ViolationCodes.BerthOccupied),
        (Broken.ChannelBusy, ViolationCodes.ChannelBusy),
        (Broken.HarbourClosed, ViolationCodes.HarbourClosed),
    ];

    public static IReadOnlyList<string> ToCodes(this Broken broken) =>
        [.. All.Where(entry => broken.HasFlag(entry.Rule)).Select(entry => entry.Code)];
}
