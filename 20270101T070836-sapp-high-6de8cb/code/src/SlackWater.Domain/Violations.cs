namespace SlackWater.Domain;

[Flags]
internal enum Violations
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

internal static class ViolationList
{
    private static readonly (Violations Violation, string Code)[] Codes =
    [
        (Violations.TideUnknown, ViolationCodes.TideUnknown),
        (Violations.BerthLength, ViolationCodes.BerthLength),
        (Violations.BerthPower, ViolationCodes.BerthPower),
        (Violations.ChannelDepth, ViolationCodes.ChannelDepth),
        (Violations.BerthDepth, ViolationCodes.BerthDepth),
        (Violations.BerthOccupied, ViolationCodes.BerthOccupied),
        (Violations.ChannelBusy, ViolationCodes.ChannelBusy),
        (Violations.HarbourClosed, ViolationCodes.HarbourClosed),
    ];

    public static IReadOnlyList<string> ToCodes(this Violations violations) =>
        [.. Codes.Where(entry => violations.HasFlag(entry.Violation)).Select(entry => entry.Code)];
}
