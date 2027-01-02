using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Calls;

/// <summary>Saves planned stays, all of them or none.</summary>
internal sealed class StaySaver(IHarbourStore store, HarbourReader harbour, IVisitPlanner planner, TimeProvider time)
{
    public async Task<Outcome<IReadOnlyList<CallResponse>>> SaveAsync(
        IReadOnlyList<DayPlanStay> stays, CancellationToken cancellationToken)
    {
        var berths = await store.Berths.Select(berth => berth.Code).ToListAsync(cancellationToken);
        if (stays.Any(stay => !berths.Contains(stay.Berth)))
        {
            return new Failure.InvalidInput(nameof(DayPlanStay.Berth), InputErrors.UnknownBerth);
        }

        await using var transaction = await store.BeginExclusiveAsync(cancellationToken);
        var ids = stays.Select(stay => stay.CallId).ToList();
        var calls = await store.Calls.Where(call => ids.Contains(call.PublicId)).ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count < stays.Count)
        {
            return new Failure.NotFound();
        }

        if (stays.Any(stay => !calls[stay.CallId].CanChangeFrom(stay.ExpectedRevision)))
        {
            return new Failure.Conflict();
        }

        var violations = await FindViolationsAsync(stays, calls, cancellationToken);
        if (violations.Count > 0)
        {
            return new Failure.BrokenRules(violations);
        }

        var now = time.GetUtcNow();
        foreach (var stay in stays)
        {
            calls[stay.CallId].Plan(stay.Berth, stay.Arrival, now);
        }

        await store.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return stays.Select(stay => CallResponse.From(calls[stay.CallId])).ToList();
    }

    /// <summary>Checks every stay in the harbour as it will be when all of them are saved.</summary>
    private async Task<IReadOnlyList<string>> FindViolationsAsync(
        IReadOnlyList<DayPlanStay> stays, Dictionary<Guid, ShipCall> calls, CancellationToken cancellationToken)
    {
        List<PlannedStay> planned = [.. stays.Select(stay =>
            new PlannedStay(stay.CallId, stay.Berth, stay.Arrival, TimeSpan.FromMinutes(calls[stay.CallId].StayMinutes)))];
        var period = new Period(planned.Min(stay => stay.Arrival), planned.Max(stay => stay.Arrival.Shift(stay.Stay)));
        var current = await harbour.ReadAsync(period, cancellationToken);
        var state = current with
        {
            PlannedStays = [.. current.PlannedStays.Where(stay => !calls.ContainsKey(stay.CallId)), .. planned],
        };
        return [.. planned
            .SelectMany(stay => planner.Check(state, calls[stay.CallId].ToVisit(), stay.BerthCode, stay.Arrival))
            .Distinct()];
    }
}
