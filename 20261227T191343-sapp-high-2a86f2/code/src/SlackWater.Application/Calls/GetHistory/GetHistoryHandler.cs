using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;

namespace SlackWater.Application.Calls.GetHistory;

internal sealed class GetHistoryHandler(IHarbourDb db) : IHandler<GetHistoryQuery, IReadOnlyList<EventResponse>>
{
    public async Task<Result<IReadOnlyList<EventResponse>>> HandleAsync(GetHistoryQuery request, CancellationToken cancellationToken)
    {
        // Every call has at least the event of its creation, so no events means no call.
        var events = await db.Calls
            .Where(call => call.PublicId == request.CallId)
            .SelectMany(call => call.Events)
            .OrderByDescending(entry => entry.Id)
            .Select(entry => new EventResponse(entry.At, entry.Kind, entry.Details))
            .ToListAsync(cancellationToken);
        return events.Count == 0 ? new Failure.NotFound(ErrorTexts.CallNotFound) : events;
    }
}
