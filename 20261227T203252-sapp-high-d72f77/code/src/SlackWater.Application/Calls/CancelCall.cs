using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Common;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid Id, int ExpectedRevision);

public sealed class CancelCallHandler(ISlackWaterDb db, TimeProvider clock)
{
    public async Task<Result<CallResponse>> HandleAsync(CancelCallCommand command, CancellationToken cancellationToken)
    {
        await using var change = await db.BeginPlanChangeAsync(cancellationToken);
        var call = await db.Calls.SingleOrDefaultAsync(call => call.PublicId == command.Id, cancellationToken);
        if (call is null)
        {
            return Failure.NotFound();
        }

        if (!call.CanChange(command.ExpectedRevision))
        {
            return Failure.Conflict();
        }

        db.Record(call, call.Cancel(), clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return CallResponse.From(call);
    }
}
