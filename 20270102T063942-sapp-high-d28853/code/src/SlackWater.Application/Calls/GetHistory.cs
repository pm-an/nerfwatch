using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;

namespace SlackWater.Application.Calls;

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

public sealed record GetHistoryQuery(Guid CallId);

public sealed class GetHistoryHandler(ISlackWaterDb db)
{
    public async Task<Result<IReadOnlyList<EventResponse>>> HandleAsync(GetHistoryQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var events = await db.Events.AsNoTracking()
            .Where(entry => entry.Call.PublicId == query.CallId)
            .OrderByDescending(entry => entry.At)
            .ThenByDescending(entry => entry.Id)
            .Select(entry => new EventResponse(entry.At, entry.Kind, entry.Details))
            .ToListAsync(cancellationToken);

        // Every call has at least the event of its creation, so none means there is no such call.
        return events.Count > 0 ? events : Failure.NotFound(ErrorTexts.CallNotFound);
    }
}
