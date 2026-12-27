using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

internal static class RevisionCheck
{
    public static Conflict? Conflict(ShipCall call, int expectedRevision) =>
        call.Status == CallStatus.Cancelled ? new Conflict(ErrorTexts.CallCancelled)
        : call.Revision != expectedRevision ? new Conflict(ErrorTexts.StaleRevision)
        : null;
}
