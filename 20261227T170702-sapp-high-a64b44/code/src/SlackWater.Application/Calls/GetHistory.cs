using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Calls;

public sealed record GetHistoryQuery(Guid CallId);

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

internal sealed class GetHistoryHandler(IHarbourDb db) : IHandler<GetHistoryQuery, EventResponse[]>
{
    public async Task<Result<EventResponse[]>> HandleAsync(GetHistoryQuery request, CancellationToken cancellationToken)
    {
        var events = await db.CallEvents.AsNoTracking()
            .Where(entry => entry.Call.PublicId == request.CallId)
            .OrderByDescending(entry => EF.Property<long>(entry, StorageKeys.Id))
            .Select(entry => new EventResponse(entry.At, entry.Kind, entry.Details))
            .ToArrayAsync(cancellationToken);

        // Every call has at least the event of its creation.
        return events.Length == 0 ? new Failure.NotFound(ErrorTexts.CallNotFound) : events;
    }
}
