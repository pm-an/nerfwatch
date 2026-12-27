using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Persistence;

namespace SlackWater.Application.Calls;

public sealed record GetHistoryQuery(Guid CallId);

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

public sealed class GetHistoryHandler(IHarbourDbContext db)
{
    public async Task<Result<IReadOnlyList<EventResponse>>> HandleAsync(GetHistoryQuery query, CancellationToken cancellationToken)
    {
        var events = await db.CallEvents.AsNoTracking()
            .Where(callEvent => callEvent.Call!.PublicId == query.CallId)
            .OrderByDescending(callEvent => callEvent.At)
            .ThenByDescending(callEvent => callEvent.Id)
            .Select(callEvent => new EventResponse(callEvent.At, callEvent.Kind, callEvent.Details))
            .ToListAsync(cancellationToken);

        // Every call has at least the event of its creation, so no events means no call.
        return events.Count == 0 ? Failures.CallNotFound : Result.Success<IReadOnlyList<EventResponse>>(events);
    }
}
