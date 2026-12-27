using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Calls;
using SlackWater.Application.Harbours;
using SlackWater.Application.Outbox;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

/// <summary>Saves the stays of one or more calls, all of them or none.</summary>
internal sealed class StaySaver(IHarbourDb db, HarbourReader harbour, IVisitPlanner planner, TimeProvider time)
{
    public async Task<Result<IReadOnlyList<CallResponse>>> SaveAsync(IReadOnlyList<DayPlanStay> stays, CancellationToken cancellationToken)
    {
        await using var change = await db.BeginChangeAsync(cancellationToken);
        var ids = stays.Select(stay => stay.CallId).ToList();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId)).ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count < stays.Count)
        {
            return new Failure.NotFound();
        }

        if (stays.Any(stay => !calls[stay.CallId].AcceptsChange(stay.ExpectedRevision)))
        {
            return new Failure.Conflict();
        }

        var violations = await FindViolationsAsync(stays, calls, cancellationToken);
        if (violations.Count > 0)
        {
            return new Failure.RulesBroken(violations);
        }

        var now = time.GetUtcNow();
        foreach (var stay in stays)
        {
            db.Record(calls[stay.CallId].Plan(stay.Berth, stay.Arrival, now));
        }

        await change.CommitAsync(cancellationToken);
        return stays.Select(stay => CallResponse.From(calls[stay.CallId])).ToList();
    }

    private async Task<IReadOnlyList<string>> FindViolationsAsync(
        IReadOnlyList<DayPlanStay> stays, Dictionary<Guid, ShipCall> calls, CancellationToken cancellationToken)
    {
        var visits = calls.ToDictionary(call => call.Key, call => call.Value.ToVisit());
        var planned = stays.Select(stay => new PlannedStay(stay.CallId, stay.Berth, stay.Arrival, visits[stay.CallId].Stay)).ToList();
        var state = await harbour.ReadAsync(
            planned.Min(stay => stay.Arrival),
            planned.Max(stay => stay.Arrival.AddUpToLimit(stay.Stay)),
            cancellationToken);
        var stateWithStays = state.WithStays(planned);
        return [.. planned.SelectMany(stay => planner.Check(stateWithStays, visits[stay.CallId], stay.BerthCode, stay.Arrival)).Distinct()];
    }
}
