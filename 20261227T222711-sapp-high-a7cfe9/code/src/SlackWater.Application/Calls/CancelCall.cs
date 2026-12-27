using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Common;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid Id, int ExpectedRevision);

public sealed class CancelCallHandler(IHarbourDbContext db, CallJournal journal)
{
    public Task<Result<CallResponse>> HandleAsync(CancelCallCommand command, CancellationToken cancellationToken) =>
        db.WithPlanLockAsync(() => CancelAsync(command, cancellationToken), cancellationToken);

    private async Task<Result<CallResponse>> CancelAsync(CancelCallCommand command, CancellationToken cancellationToken)
    {
        var call = await db.Calls.SingleOrDefaultAsync(candidate => candidate.PublicId == command.Id, cancellationToken);
        if (CallRules.RefuseChange(call, command.ExpectedRevision) is { } refusal)
        {
            return refusal;
        }

        call!.Cancel();
        journal.Record(call, CallEventKind.Cancelled);
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}
