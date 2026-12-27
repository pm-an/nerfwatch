using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.DayPlans;

/// <summary>Saves all given stays or none, checked on the harbour as it will be with all of them in place.</summary>
internal sealed class StaySaver(IHarbourDb db, IVisitPlanner planner, TimeProvider clock)
{
    public Task<Result<IReadOnlyList<CallResponse>>> SaveAsync(IReadOnlyList<DayPlanStay> stays, CancellationToken cancellationToken) =>
        db.ChangeHarbourAsync(inTransaction => SaveInTransactionAsync(stays, inTransaction), cancellationToken);

    private async Task<Result<IReadOnlyList<CallResponse>>> SaveInTransactionAsync(
        IReadOnlyList<DayPlanStay> stays,
        CancellationToken cancellationToken)
    {
        var ids = stays.Select(stay => stay.CallId).ToArray();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId)).ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count < stays.Count)
        {
            return new Failure.NotFound(ErrorTexts.CallNotFound);
        }

        if (stays.Any(stay => !calls[stay.CallId].CanChangeFrom(stay.ExpectedRevision)))
        {
            return new Failure.Conflict(ErrorTexts.CallChanged);
        }

        var harbour = await db.LoadHarbourAsync(cancellationToken);
        var violations = Violations(harbour, stays, calls);
        if (violations.Count > 0)
        {
            return new Failure.RulesBroken(violations);
        }

        var now = clock.GetUtcNow();
        foreach (var stay in stays)
        {
            calls[stay.CallId].PlanAt(stay.Berth, stay.Arrival, now);
        }

        await db.SaveChangesAsync(cancellationToken);
        return stays.Select(stay => CallResponse.Of(calls[stay.CallId])).ToArray();
    }

    private List<string> Violations(HarbourState harbour, IReadOnlyList<DayPlanStay> stays, Dictionary<Guid, ShipCall> calls)
    {
        var planned = harbour with
        {
            PlannedStays =
            [
                .. harbour.PlannedStays.Where(stay => !calls.ContainsKey(stay.CallId)),
                .. stays.Select(stay => new PlannedStay(stay.CallId, stay.Berth, stay.Arrival, calls[stay.CallId].Visit().Stay)),
            ],
        };
        return [.. stays.SelectMany(stay => planner.Check(planned, calls[stay.CallId].Visit(), stay.Berth, stay.Arrival)).Distinct()];
    }
}
