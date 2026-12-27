using System.Globalization;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

/// <summary>The texts in the history of a call.</summary>
internal static class EventDetails
{
    public const string Cancelled = "The call was cancelled.";

    public static string Created(ShipCall call) => $"Requested for {Format(call.RequestedArrival)}.";

    public static string Planned(Slot slot) => $"Berth {slot.BerthCode}, {Format(slot.Arrival)}.";

    public static string ClosedBy(string reason) => $"Closure: {reason}";

    private static string Format(DateTimeOffset time) =>
        time.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
}
