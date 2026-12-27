using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Data;
using SlackWater.Application.Results;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetHistoryQuery(Guid CallId);

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

public sealed class GetHistoryHandler(IHarbourDb db)
{
    public async Task<Result<IReadOnlyList<EventResponse>>> HandleAsync(
        GetHistoryQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var events = await db.Events.AsNoTracking()
            .Where(entry => entry.Call!.PublicId == query.CallId)
            .OrderByDescending(entry => entry.At)
            .ThenByDescending(entry => entry.Id)
            .Select(entry => new EventResponse(entry.At, entry.Kind, entry.Details))
            .ToListAsync(cancellationToken);

        // Every call has at least the event of its creation.
        return events.Count == 0 ? Failure.NotFound() : events;
    }
}
