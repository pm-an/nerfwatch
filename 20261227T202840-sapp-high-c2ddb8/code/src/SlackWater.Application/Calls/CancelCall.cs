using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid CallId, int ExpectedRevision);

internal sealed class CancelCallHandler(ISlackWaterDb db, CallJournal journal, TimeProvider clock)
    : IUseCase<CancelCallCommand, CallResponse>
{
    public Task<Result<CallResponse>> HandleAsync(CancelCallCommand request, CancellationToken cancellationToken) =>
        db.ChangeHarbourAsync(token => CancelAsync(request, token), cancellationToken);

    private async Task<Result<CallResponse>> CancelAsync(CancelCallCommand request, CancellationToken cancellationToken)
    {
        var call = await db.Calls.SingleOrDefaultAsync(call => call.PublicId == request.CallId, cancellationToken);
        if (call is null)
        {
            return new UnknownCall();
        }

        if (call.RefusesChange(request.ExpectedRevision) is { } refusal)
        {
            return refusal;
        }

        journal.Record(call.Cancel(clock.GetUtcNow()));
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}
