using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record GetHistoryQuery(Guid CallId);

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

internal sealed class GetHistoryHandler(ISlackWaterDb db) : IRequestHandler<GetHistoryQuery, IReadOnlyList<EventResponse>>
{
    public async Task<Result<IReadOnlyList<EventResponse>>> HandleAsync(
        GetHistoryQuery request,
        CancellationToken cancellationToken)
    {
        var events = await db.Calls
            .AsNoTracking()
            .Where(call => call.PublicId == request.CallId)
            .Select(call => call.Events
                .OrderByDescending(change => change.At)
                .ThenByDescending(change => change.Id)
                .Select(change => new EventResponse(change.At, change.Kind, change.Details))
                .ToList())
            .FirstOrDefaultAsync(cancellationToken);
        return events is null ? new UnknownCall() : events;
    }
}
