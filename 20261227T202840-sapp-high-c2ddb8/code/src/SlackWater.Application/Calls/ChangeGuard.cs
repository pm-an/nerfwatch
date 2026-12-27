using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

internal static class ChangeGuard
{
    public static Failure? RefusesChange(this ShipCall call, int expectedRevision)
    {
        if (call.Status == CallStatus.Cancelled)
        {
            return new CallIsCancelled();
        }

        return call.Revision == expectedRevision ? null : new StaleRevision();
    }
}
