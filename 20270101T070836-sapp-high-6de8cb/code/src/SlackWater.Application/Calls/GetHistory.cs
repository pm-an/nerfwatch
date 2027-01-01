using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Calls;

public sealed record EventResponse(
    DateTimeOffset At,
    [property: JsonConverter(typeof(JsonStringEnumConverter<CallEventKind>))] CallEventKind Kind,
    string Details);

public sealed class GetHistoryHandler(IHarbourDb db)
{
    public async Task<Result<IReadOnlyList<EventResponse>>> HandleAsync(
        Guid callId, CancellationToken cancellationToken)
    {
        if (!await db.Calls.AnyAsync(call => call.PublicId == callId, cancellationToken))
        {
            return new Missing(ErrorTexts.UnknownCall);
        }

        return await db.Events.AsNoTracking()
            .Where(entry => entry.Call.PublicId == callId)
            .OrderByDescending(entry => entry.At)
            .ThenByDescending(entry => entry.Id)
            .Select(entry => new EventResponse(entry.At, entry.Kind, entry.Details))
            .ToListAsync(cancellationToken);
    }
}
