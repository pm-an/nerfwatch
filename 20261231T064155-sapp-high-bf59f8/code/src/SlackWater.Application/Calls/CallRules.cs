using SlackWater.Application.Data;
using SlackWater.Application.Results;

namespace SlackWater.Application.Calls;

internal static class CallRules
{
    /// <summary>Why the call cannot be changed by someone who saw the expected revision, or null when it can.</summary>
    public static Failure? RefusalOfChange(this ShipCall call, int expectedRevision)
    {
        if (call.Status == CallStatus.Cancelled)
        {
            return Failure.Conflict(ErrorTexts.CallCancelled);
        }

        return call.Revision == expectedRevision ? null : Failure.Conflict(ErrorTexts.StaleRevision);
    }
}
