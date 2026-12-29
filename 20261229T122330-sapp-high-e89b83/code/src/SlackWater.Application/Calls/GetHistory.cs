using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Calls;

public sealed record GetHistoryQuery(Guid Id);

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

internal sealed class GetHistoryHandler(IHarbourDb db) : IHandler<GetHistoryQuery, IReadOnlyList<EventResponse>>
{
    public async Task<Result<IReadOnlyList<EventResponse>>> HandleAsync(GetHistoryQuery request, CancellationToken cancellationToken)
    {
        var events = await db.CallEvents
            .Where(change => change.Call.PublicId == request.Id)
            .OrderByDescending(change => change.Id)
            .Select(change => new EventResponse(change.At, change.Kind, change.Details))
            .ToListAsync(cancellationToken);

        // Every call has at least the event of its creation.
        return events.Count == 0 ? new Failure.UnknownCall() : events;
    }
}
