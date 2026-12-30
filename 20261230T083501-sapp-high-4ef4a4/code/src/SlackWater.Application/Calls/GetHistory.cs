using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetHistoryQuery(Guid CallId);

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

internal sealed class GetHistoryHandler(IHarbourDb db) : IHandler<GetHistoryQuery, IReadOnlyList<EventResponse>>
{
    public async Task<Result<IReadOnlyList<EventResponse>>> HandleAsync(
        GetHistoryQuery request,
        CancellationToken cancellationToken)
    {
        var events = await db.CallEvents.AsNoTracking()
            .Where(entry => entry.CallId == request.CallId)
            .OrderByDescending(entry => EF.Property<long>(entry, StorageNames.EventNumber))
            .Select(entry => new EventResponse(entry.At, entry.Kind, entry.Details))
            .ToArrayAsync(cancellationToken);

        // Every call has at least the event of its creation.
        return events.Length == 0 ? new Failure.NotFound(ErrorTexts.CallUnknown) : events;
    }
}
