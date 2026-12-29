using SlackWater.Application.Common;

namespace SlackWater.Application.Calls;

internal static class EventDetails
{
    public const string Cancelled = "The call was cancelled.";

    public static string Created(DateTimeOffset requestedArrival) => $"Requested arrival {requestedArrival.ToText()}";

    public static string Planned(string berth, DateTimeOffset arrival) => $"Berth {berth}, arrival {arrival.ToText()}";

    public static string ClosureAffected(string reason) => $"Harbour closed: {reason}";
}
