using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetHistoryQuery(Guid CallId);

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

public sealed class GetHistoryHandler(IHarbourDb db)
{
    public async Task<Result<IReadOnlyList<EventResponse>>> HandleAsync(GetHistoryQuery query, CancellationToken cancellationToken)
    {
        var events = await db.CallEvents
            .Where(callEvent => callEvent.Call.PublicId == query.CallId)
            .OrderByDescending(callEvent => callEvent.Id)
            .Select(callEvent => new EventResponse(callEvent.At, callEvent.Kind, callEvent.Details))
            .ToListAsync(cancellationToken);

        // Creating a call writes its first event, so a call without events does not exist.
        return events.Count == 0
            ? new Failed<IReadOnlyList<EventResponse>>(new NotFound(ErrorTexts.UnknownCall))
            : new Success<IReadOnlyList<EventResponse>>(events);
    }
}
