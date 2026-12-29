using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

public sealed class GetHistoryHandler(IHarbourDb db)
{
    public async Task<Result<IReadOnlyList<EventResponse>>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!await db.Calls.AnyAsync(call => call.PublicId == id, cancellationToken))
        {
            return Failure.UnknownCall();
        }

        return await db.CallEvents.AsNoTracking()
            .Where(item => item.Call.PublicId == id)
            .OrderByDescending(item => item.At)
            .ThenByDescending(item => item.Id)
            .Select(item => new EventResponse(item.At, item.Kind, item.Details))
            .ToArrayAsync(cancellationToken);
    }
}
