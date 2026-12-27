using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

internal static class CallRevision
{
    /// <summary>Why a change that was based on the expected revision may not be made, or null when it may.</summary>
    public static Conflict? ConflictWith(this ShipCall call, int expectedRevision) => call switch
    {
        { Status: CallStatus.Cancelled } => new Conflict(ErrorTexts.CallCancelled),
        _ when call.Revision != expectedRevision => new Conflict(ErrorTexts.CallChanged),
        _ => null,
    };
}
