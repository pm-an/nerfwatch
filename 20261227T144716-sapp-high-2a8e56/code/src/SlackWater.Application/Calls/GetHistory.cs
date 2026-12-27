using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

public sealed class GetHistoryHandler(ISlackWaterDb db)
{
    public async Task<Outcome<IReadOnlyList<EventResponse>>> HandleAsync(Guid callId, CancellationToken cancellationToken)
    {
        var events = await db.CallEvents
            .Where(entry => entry.Call.PublicId == callId)
            .OrderByDescending(entry => entry.Id)
            .Select(entry => new EventResponse(entry.At, entry.Kind, entry.Details))
            .ToArrayAsync(cancellationToken);

        // Every call has at least the event of its creation.
        return events.Length == 0 ? new Failure.UnknownCall() : events;
    }
}
