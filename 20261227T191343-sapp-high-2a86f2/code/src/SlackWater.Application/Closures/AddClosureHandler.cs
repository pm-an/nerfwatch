using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Closures;

internal sealed class AddClosureHandler(IHarbourDb db, TimeProvider clock) : IHandler<AddClosureCommand, AddClosureResponse>
{
    public Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand request, CancellationToken cancellationToken) =>
        db.ChangeHarbourAsync(inTransaction => AddAsync(new Closure(request.From, request.To, request.Reason), inTransaction), cancellationToken);

    private async Task<Result<AddClosureResponse>> AddAsync(Closure closure, CancellationToken cancellationToken)
    {
        var stored = HarbourClosure.Of(closure);
        db.Closures.Add(stored);
        var affected = await AffectedCallsAsync(closure, cancellationToken);
        var now = clock.GetUtcNow();
        foreach (var call in affected)
        {
            call.RequireReplan(closure, now);
        }

        await db.SaveChangesAsync(cancellationToken);
        return new AddClosureResponse(ClosureResponse.Of(stored), [.. affected.Select(CallResponse.Of)]);
    }

    private async Task<List<ShipCall>> AffectedCallsAsync(Closure closure, CancellationToken cancellationToken)
    {
        var rules = await db.Rules.AsNoTracking().ToListAsync(cancellationToken);
        var present = await db.PlannedIn(closure.From, closure.To).OrderBy(call => call.PlannedArrival).ToListAsync(cancellationToken);
        var affected = ClosureEffect.AffectedStays(closure, rules, present.Select(call => call.PlannedStay())).Select(stay => stay.CallId).ToHashSet();
        return [.. present.Where(call => affected.Contains(call.PublicId))];
    }
}
