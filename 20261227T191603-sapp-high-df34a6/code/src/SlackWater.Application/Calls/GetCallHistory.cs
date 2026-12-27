using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetCallHistoryQuery(Guid CallId);

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

public sealed class GetCallHistoryHandler(IHarbourDbContext db)
{
    public async Task<Result<IReadOnlyList<EventResponse>>> HandleAsync(
        GetCallHistoryQuery query,
        CancellationToken cancellationToken)
    {
        var events = await db.CallEvents.AsNoTracking()
            .Where(change => change.Call.PublicId == query.CallId)
            .OrderByDescending(change => change.Id)
            .Select(change => new EventResponse(change.At, change.Kind, change.Details))
            .ToListAsync(cancellationToken);

        // Every call has at least the event of its creation.
        return events.Count == 0 ? new NotFound(ErrorTexts.UnknownCall) : events;
    }
}
