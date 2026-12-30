using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid CallId, int ExpectedRevision);

public sealed class CancelCallHandler(ISlackWaterDb db, TimeProvider clock)
{
    public async Task<Result<CallResponse>> HandleAsync(CancelCallCommand command, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginHarbourTransactionAsync(cancellationToken);
        var call = await db.Calls.SingleOrDefaultAsync(call => call.PublicId == command.CallId, cancellationToken);
        if (call is null)
        {
            return Failure.NotFound();
        }

        if (call.Status == CallStatus.Cancelled)
        {
            return Failure.Conflict(ErrorTexts.Cancelled);
        }

        if (call.Revision != command.ExpectedRevision)
        {
            return Failure.Conflict(ErrorTexts.StaleRevision);
        }

        call.Cancel(clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CallResponse.From(call);
    }
}
