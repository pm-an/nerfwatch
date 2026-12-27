using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid CallId, int ExpectedRevision);

public sealed class CancelCallHandler(ISlackWaterDb db, CallJournal journal)
{
    public Task<Result<CallResponse>> HandleAsync(CancelCallCommand command, CancellationToken cancellationToken) =>
        db.RunExclusivelyAsync(() => CancelAsync(command, cancellationToken), cancellationToken);

    private async Task<Result<CallResponse>> CancelAsync(CancelCallCommand command, CancellationToken cancellationToken)
    {
        var call = await db.Calls.SingleOrDefaultAsync(found => found.PublicId == command.CallId, cancellationToken);
        if (call is null)
        {
            return Failures.NotFound();
        }

        if (!call.CanChangeFrom(command.ExpectedRevision))
        {
            return Failures.Conflict();
        }

        call.Cancel();
        journal.Record(call, CallEventKind.Cancelled);
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}
