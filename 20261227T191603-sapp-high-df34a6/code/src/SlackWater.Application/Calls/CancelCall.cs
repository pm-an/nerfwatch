using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid CallId, int ExpectedRevision);

public sealed class CancelCallHandler(IHarbourDbContext db, TimeProvider clock)
{
    public async Task<Result<CallResponse>> HandleAsync(CancelCallCommand command, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginPlanChangeAsync(cancellationToken);
        var call = await db.Calls.SingleOrDefaultAsync(candidate => candidate.PublicId == command.CallId, cancellationToken);
        if (call is null)
        {
            return new NotFound(ErrorTexts.UnknownCall);
        }

        if (!call.CanChangeFrom(command.ExpectedRevision))
        {
            return new Conflict(ErrorTexts.StaleCall);
        }

        call.Cancel(clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CallResponse.From(call);
    }
}
