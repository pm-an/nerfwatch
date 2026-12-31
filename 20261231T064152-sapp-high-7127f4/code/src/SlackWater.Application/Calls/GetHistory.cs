using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetHistoryQuery(Guid CallId);

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

internal sealed class GetHistoryHandler(IHarbourDb db) : IHandler<GetHistoryQuery, IReadOnlyList<EventResponse>>
{
    public async Task<Result<IReadOnlyList<EventResponse>>> HandleAsync(GetHistoryQuery request, CancellationToken cancellationToken)
    {
        var events = await db.Calls
            .Where(call => call.PublicId == request.CallId)
            .Select(call => call.Events
                .OrderByDescending(entry => entry.Id)
                .Select(entry => new EventResponse(entry.At, entry.Kind, entry.Details))
                .ToList())
            .SingleOrDefaultAsync(cancellationToken);
        return events is null ? new Failure.UnknownCall() : events;
    }
}
