using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Calls;

public sealed record GetHistoryQuery(Guid CallId);

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

public sealed class GetHistoryHandler(ISlackWaterDb db)
{
    public async Task<Result<IReadOnlyList<EventResponse>>> HandleAsync(
        GetHistoryQuery query,
        CancellationToken cancellationToken)
    {
        if (!await db.Calls.AnyAsync(call => call.PublicId == query.CallId, cancellationToken))
        {
            return Failures.NotFound();
        }

        return await db.Events.AsNoTracking()
            .Where(entry => entry.Call.PublicId == query.CallId)
            .OrderByDescending(entry => entry.At)
            .ThenByDescending(entry => entry.Id)
            .Select(entry => new EventResponse(entry.At, entry.Kind, entry.Details))
            .ToListAsync(cancellationToken);
    }
}
