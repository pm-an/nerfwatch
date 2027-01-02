using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Calls;

public sealed record GetHistoryQuery(Guid CallId);

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

internal sealed class GetHistoryHandler(IHarbourStore store) : IHandler<GetHistoryQuery, IReadOnlyList<EventResponse>>
{
    public async Task<Outcome<IReadOnlyList<EventResponse>>> HandleAsync(GetHistoryQuery request, CancellationToken cancellationToken)
    {
        var events = await store.CallEvents
            .Where(item => item.Call.PublicId == request.CallId)
            .OrderByDescending(item => item.Id)
            .Select(item => new EventResponse(item.At, item.Kind, item.Details))
            .ToListAsync(cancellationToken);

        // Every call has at least the event of its creation.
        return events.Count > 0 ? events : new Failure.NotFound();
    }
}
