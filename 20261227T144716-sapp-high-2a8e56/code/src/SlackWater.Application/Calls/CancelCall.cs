using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid CallId, int ExpectedRevision);

public sealed class CancelCallHandler(ISlackWaterDb db, CallJournal journal)
{
    public async Task<Outcome<CallResponse>> HandleAsync(CancelCallCommand command, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginPlanChangeAsync(cancellationToken);
        var call = await db.Calls.SingleOrDefaultAsync(call => call.PublicId == command.CallId, cancellationToken);
        if (call is null)
        {
            return new Failure.UnknownCall();
        }

        if (!call.CanChangeFrom(command.ExpectedRevision))
        {
            return new Failure.Conflict();
        }

        journal.Record(call, call.Cancel(), EventDetails.Cancelled);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CallResponse.From(call);
    }
}
