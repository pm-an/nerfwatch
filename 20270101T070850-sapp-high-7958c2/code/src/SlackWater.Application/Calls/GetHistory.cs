using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Calls;

public sealed record GetHistoryQuery(Guid CallId);

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

internal sealed class GetHistoryHandler(IHarbourDb db) : IHandler<GetHistoryQuery, EventResponse[]>
{
    public async Task<Result<EventResponse[]>> HandleAsync(GetHistoryQuery request, CancellationToken cancellationToken)
    {
        // A call always has the event of its creation, so no events means no call.
        var events = await db.Calls.AsNoTracking()
            .Where(call => call.PublicId == request.CallId)
            .SelectMany(call => call.Events)
            .OrderByDescending(change => change.Id)
            .Select(change => new EventResponse(change.At, change.Kind, change.Details))
            .ToArrayAsync(cancellationToken);
        return events.Length == 0 ? new Failure.NotFound(ErrorTexts.UnknownCall) : events;
    }
}
