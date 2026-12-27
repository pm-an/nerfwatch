using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Persistence;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid CallId, int ExpectedRevision);

public sealed class CancelCallHandler(IHarbourDbContext db, CallRecorder recorder)
{
    public async Task<Result<CallResponse>> HandleAsync(CancelCallCommand command, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginPlanChangeAsync(cancellationToken);
        var call = await db.Calls.SingleOrDefaultAsync(c => c.PublicId == command.CallId, cancellationToken);
        if (call is null)
        {
            return Failures.CallNotFound;
        }

        if (!call.AcceptsChange(command.ExpectedRevision))
        {
            return Failures.CallChanged;
        }

        recorder.Cancel(call);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success(CallResponse.From(call));
    }
}
