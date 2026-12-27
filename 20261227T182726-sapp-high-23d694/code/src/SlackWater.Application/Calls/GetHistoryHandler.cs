using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;

namespace SlackWater.Application.Calls;

internal sealed class GetHistoryHandler(IHarbourDb db) : IHandler<GetHistoryQuery, IReadOnlyList<EventResponse>>
{
    public async Task<Result<IReadOnlyList<EventResponse>>> HandleAsync(GetHistoryQuery request, CancellationToken cancellationToken)
    {
        var events = await db.CallEvents.AsNoTracking()
            .Where(change => change.Call.PublicId == request.CallId)
            .OrderByDescending(change => change.Id)
            .Select(change => new EventResponse(change.At, change.Kind, change.Details))
            .ToListAsync(cancellationToken);

        // Creating a call writes its first event, so a call without events does not exist.
        return events.Count == 0 ? new Failure.NotFound() : events;
    }
}
