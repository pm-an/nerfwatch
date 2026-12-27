using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;

namespace SlackWater.Application.Calls;

public sealed record CancelCallCommand(Guid CallId, int ExpectedRevision);

internal sealed class CancelCallHandler(IHarbourStore store, TimeProvider clock) : IRequestHandler<CancelCallCommand, CallResponse>
{
    public Task<Result<CallResponse>> HandleAsync(CancelCallCommand request, CancellationToken cancellationToken) =>
        store.ChangeAsync<CallResponse>(
            async token =>
            {
                var call = await store.Calls.SingleOrDefaultAsync(candidate => candidate.PublicId == request.CallId, token);
                if (call is null)
                {
                    return new NotFound(ErrorTexts.CallNotFound);
                }

                if (call.ConflictWith(request.ExpectedRevision) is { } conflict)
                {
                    return conflict;
                }

                call.Cancel(clock.GetUtcNow());
                return CallResponse.From(call);
            },
            cancellationToken);
}
