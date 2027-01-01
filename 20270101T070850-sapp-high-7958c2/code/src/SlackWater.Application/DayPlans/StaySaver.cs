using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.DayPlans;

/// <summary>Saves stays when the harbour allows all of them together, and otherwise none.</summary>
internal sealed class StaySaver(IHarbourDb db, HarbourReader harbour, IVisitPlanner planner, TimeProvider clock)
{
    public async Task<Result<CallResponse[]>> SaveAsync(IReadOnlyList<DayPlanStay> stays, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginExclusiveAsync(cancellationToken);
        var berths = await db.Berths.AsNoTracking().Select(berth => berth.Code).ToListAsync(cancellationToken);
        if (stays.Any(stay => !berths.Contains(stay.Berth)))
        {
            return new Failure.Invalid(nameof(DayPlanStay.Berth).ToLowerInvariant(), ErrorTexts.UnknownBerth);
        }

        var ids = stays.Select(stay => stay.CallId).ToArray();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId)).ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count < stays.Count)
        {
            return new Failure.NotFound(ErrorTexts.UnknownCall);
        }

        if (stays.Any(stay => !calls[stay.CallId].CanChangeFrom(stay.ExpectedRevision)))
        {
            return new Failure.Conflict(ErrorTexts.CallChanged);
        }

        var violations = await FindViolationsAsync(stays, calls, cancellationToken);
        if (violations.Length > 0)
        {
            return new Failure.BrokenRules(violations);
        }

        foreach (var stay in stays)
        {
            calls[stay.CallId].Plan(stay.Berth, stay.Arrival, clock.GetUtcNow());
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return stays.Select(stay => CallResponse.For(calls[stay.CallId])).ToArray();
    }

    private async Task<string[]> FindViolationsAsync(
        IReadOnlyList<DayPlanStay> stays,
        Dictionary<Guid, ShipCall> calls,
        CancellationToken cancellationToken)
    {
        PlannedStay[] sent = [.. stays.Select(stay => new PlannedStay(stay.CallId, stay.Berth, stay.Arrival, calls[stay.CallId].Visit.Stay))];
        var state = await harbour.ReadAsync(Period.Covering(sent.Select(stay => Period.Of(stay.Arrival, stay.Stay))), cancellationToken);
        var planned = state with
        {
            PlannedStays = [.. state.PlannedStays.Where(stay => !calls.ContainsKey(stay.CallId)), .. sent],
        };
        return [.. sent.SelectMany(stay => planner.Check(planned, calls[stay.CallId].Visit, stay.BerthCode, stay.Arrival)).Distinct()];
    }
}
