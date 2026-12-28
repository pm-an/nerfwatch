using System.Linq.Expressions;
using SlackWater.Domain;

namespace SlackWater.Application.Harbour;

internal static class CallQueries
{
    /// <summary>A call that waits for a place, for the first time or again.</summary>
    public static readonly Expression<Func<ShipCall, bool>> NeedsPlan =
        call => call.Status == CallStatus.Waiting || call.Status == CallStatus.NeedsReplan;
}
