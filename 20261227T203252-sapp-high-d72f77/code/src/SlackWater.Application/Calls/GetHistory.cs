using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetHistoryQuery(Guid Id);

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

public sealed class GetHistoryHandler(ISlackWaterDb db)
{
    public async Task<Result<EventResponse[]>> HandleAsync(GetHistoryQuery query, CancellationToken cancellationToken)
    {
        var events = await db.CallEvents
            .AsNoTracking()
            .Where(entry => entry.Call!.PublicId == query.Id)
            .OrderByDescending(entry => entry.At)
            .ThenByDescending(entry => entry.Id)
            .Select(entry => new EventResponse(entry.At, entry.Kind, entry.Details))
            .ToArrayAsync(cancellationToken);

        // Every call has at least the event of its creation.
        return events.Length == 0 ? Failure.NotFound() : events;
    }
}
