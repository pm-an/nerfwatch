using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Data;
using SlackWater.Application.Results;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

/// <summary>Saves the stays of one or more calls, all of them or none.</summary>
public sealed class StaySaver(IHarbourDb db, HarbourReader reader, IVisitPlanner planner, CallLog log)
{
    /// <returns>The saved calls in the order of the stays.</returns>
    public async Task<Result<IReadOnlyList<CallResponse>>> SaveAsync(
        IReadOnlyList<DayPlanStay> stays, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(stays);
        await using var transaction = await db.BeginExclusiveAsync(cancellationToken);
        var berths = (await reader.BerthsAsync(cancellationToken)).Select(berth => berth.Code).ToHashSet();
        if (!stays.All(stay => berths.Contains(stay.Berth)))
        {
            return Failure.Invalid("berth", Messages.UnknownBerth);
        }

        var ids = stays.Select(stay => stay.CallId).ToList();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId))
            .ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count < ids.Count)
        {
            return Failure.NotFound();
        }

        if (!stays.All(stay => calls[stay.CallId].AcceptsChange(stay.ExpectedRevision)))
        {
            return Failure.Conflict();
        }

        var violations = await CheckAsync(stays, calls, cancellationToken);
        if (violations.Count > 0)
        {
            return Failure.RulesBroken(violations);
        }

        foreach (var stay in stays)
        {
            var call = calls[stay.CallId];
            log.Record(call, call.Plan(stay.Berth, stay.Arrival), CallLog.Describe(stay.Berth, stay.Arrival));
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return stays.Select(stay => CallResponse.From(calls[stay.CallId])).ToList();
    }

    private async Task<IReadOnlyList<string>> CheckAsync(
        IReadOnlyList<DayPlanStay> stays, Dictionary<Guid, ShipCall> calls, CancellationToken cancellationToken)
    {
        var added = stays.Select(stay => (
            Visit: calls[stay.CallId].ToVisit(),
            Stay: new PlannedStay(stay.CallId, stay.Berth, stay.Arrival, calls[stay.CallId].Stay))).ToList();
        var state = await reader.StateAsync(added.Select(entry => (entry.Stay.Arrival, entry.Stay.Stay)), cancellationToken);
        return planner.CheckAll(state, added);
    }
}
