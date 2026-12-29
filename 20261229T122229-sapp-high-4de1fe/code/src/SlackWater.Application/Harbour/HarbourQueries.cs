using System.Linq.Expressions;
using SlackWater.Application.Data;

namespace SlackWater.Application.Harbour;

internal static class HarbourQueries
{
    /// <summary>Planned calls whose stay reaches into the period. Callers widen it by the transit times.</summary>
    public static Expression<Func<CallEntity, bool>> PlannedBetween(DateTimeOffset from, DateTimeOffset to) =>
        call => call.Status == CallStatus.Planned
            && call.PlannedArrival < to
            && call.PlannedArrival!.Value.AddMinutes(call.StayMinutes) > from;
}
