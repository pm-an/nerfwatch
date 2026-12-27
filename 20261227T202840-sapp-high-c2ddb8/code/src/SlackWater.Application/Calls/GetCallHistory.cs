using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetCallHistoryQuery(Guid CallId);

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

internal sealed class GetCallHistoryHandler(ISlackWaterDb db)
    : IUseCase<GetCallHistoryQuery, IReadOnlyList<EventResponse>>
{
    public async Task<Result<IReadOnlyList<EventResponse>>> HandleAsync(
        GetCallHistoryQuery request, CancellationToken cancellationToken)
    {
        var events = await db.CallEvents
            .AsNoTracking()
            .Where(callEvent => callEvent.Call.PublicId == request.CallId)
            .OrderByDescending(callEvent => callEvent.At)
            .ThenByDescending(callEvent => callEvent.Id)
            .Select(callEvent => new EventResponse(callEvent.At, callEvent.Kind, callEvent.Details))
            .ToListAsync(cancellationToken);

        // Every call has at least the event of its creation.
        return events.Count == 0 ? new UnknownCall() : events;
    }
}
