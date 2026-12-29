using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid Id, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

internal sealed class PlanCallHandler(IHarbourDb db, IVisitPlanner planner, TimeProvider clock)
    : IHandler<PlanCallCommand, CallResponse>
{
    public Task<Result<CallResponse>> HandleAsync(PlanCallCommand request, CancellationToken cancellationToken) =>
        db.InTurnAsync(turn => PlanAsync(request, turn), cancellationToken);

    private async Task<Result<CallResponse>> PlanAsync(PlanCallCommand request, CancellationToken cancellationToken)
    {
        var state = await db.ReadStateAsync(cancellationToken);
        if (state.Berths.All(berth => berth.Code != request.Berth))
        {
            return new Failure.InvalidInput(nameof(request.Berth), InputErrors.UnknownBerth);
        }

        var call = await db.Calls.SingleOrDefaultAsync(call => call.PublicId == request.Id, cancellationToken);
        if (call is null)
        {
            return new Failure.UnknownCall();
        }

        if (!call.CanChange(request.ExpectedRevision))
        {
            return new Failure.ChangedCall();
        }

        var violations = planner.Check(state, call.ToVisit(), request.Berth, request.Arrival);
        if (violations.Count > 0)
        {
            return new Failure.BrokenRules(violations);
        }

        db.Record(call.Plan(new Slot(request.Berth, request.Arrival), clock.GetUtcNow()));
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.Of(call);
    }
}
