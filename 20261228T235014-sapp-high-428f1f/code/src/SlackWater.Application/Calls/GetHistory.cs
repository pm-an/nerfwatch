using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Calls;

public sealed record GetHistoryQuery(Guid CallId);

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);

public sealed class GetHistoryHandler(ISlackWaterDb db) : IHandler<GetHistoryQuery, List<EventResponse>>
{
    public async Task<Result<List<EventResponse>>> HandleAsync(GetHistoryQuery query, CancellationToken cancellationToken)
    {
        var history = await db.Calls.AsNoTracking()
            .Where(call => call.PublicId == query.CallId)
            .Select(call => call.Events
                .OrderByDescending(line => line.Id)
                .Select(line => new EventResponse(line.At, line.Kind, line.Details))
                .ToList())
            .SingleOrDefaultAsync(cancellationToken);
        return history is null ? new Failure.NotFound(ErrorTexts.UnknownCall) : history;
    }
}
