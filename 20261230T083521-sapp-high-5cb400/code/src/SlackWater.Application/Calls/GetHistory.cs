using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Calls;

public sealed record GetHistoryQuery(Guid CallId);

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

public sealed class GetHistoryHandler(ISlackWaterDb db)
{
    public async Task<Result<List<EventResponse>>> HandleAsync(GetHistoryQuery query, CancellationToken cancellationToken)
    {
        var events = await db.CallEvents
            .AsNoTracking()
            .Where(entry => entry.Call.PublicId == query.CallId)
            .OrderByDescending(entry => entry.At)
            .ThenByDescending(entry => entry.Id)
            .Select(entry => new EventResponse(entry.At, entry.Kind, entry.Details))
            .ToListAsync(cancellationToken);

        // Every call has at least the event of its creation.
        return events.Count > 0 ? events : Failure.NotFound();
    }
}
