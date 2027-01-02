using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid CallId, int ExpectedRevision);

public sealed class CancelCallHandler(ISlackWaterDb db, ChangeLog changes)
{
    public async Task<Result<CallResponse>> HandleAsync(CancelCallCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        await using var change = await db.BeginChangeAsync(cancellationToken);
        var call = await db.Calls.SingleOrDefaultAsync(candidate => candidate.PublicId == command.CallId, cancellationToken);
        if (call is null)
        {
            return Failure.NotFound(ErrorTexts.CallNotFound);
        }

        if (call.Status == CallStatus.Cancelled || call.Revision != command.ExpectedRevision)
        {
            return Failure.Conflict(ErrorTexts.CallChanged);
        }

        call.Cancel();
        changes.Record(call, CallEventKind.Cancelled, EventTexts.Cancelled);
        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return CallResponse.From(call);
    }
}
