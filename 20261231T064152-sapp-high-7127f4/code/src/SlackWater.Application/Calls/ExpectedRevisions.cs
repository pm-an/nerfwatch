using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

internal static class ExpectedRevisions
{
    /// <summary>Why a change that was based on this revision may not go through, or null when it may.</summary>
    public static Failure? RefusalOf(this ShipCall call, int expectedRevision)
    {
        if (call.Revision != expectedRevision)
        {
            return new Failure.StaleRevision();
        }

        return call.Status == CallStatus.Cancelled ? new Failure.CancelledCall() : null;
    }
}
