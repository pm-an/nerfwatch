using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid CallId, int ExpectedRevision);

internal sealed class CancelCallHandler(IHarbourDb db) : IHandler<CancelCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(CancelCallCommand request, CancellationToken cancellationToken)
    {
        await using var change = await db.BeginPlanChangeAsync(cancellationToken);
        var call = await db.Calls.SingleOrDefaultAsync(call => call.PublicId == request.CallId, cancellationToken);
        if (call is null)
        {
            return new Failure.NotFound(ErrorTexts.CallNotFound);
        }

        if (!call.Accepts(request.ExpectedRevision))
        {
            return new Failure.Conflict(ErrorTexts.CallChanged);
        }

        call.Cancel();
        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return CallResponse.From(call);
    }
}
