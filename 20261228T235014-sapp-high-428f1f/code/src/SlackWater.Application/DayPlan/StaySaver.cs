using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Harbours;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.DayPlan;

/// <summary>Saves the stays of one or more calls, all of them or none.</summary>
public sealed class StaySaver(ISlackWaterDb db, HarbourReader harbour, IVisitPlanner planner, TimeProvider clock)
{
    private static readonly Failure UnknownBerth = Failure.Invalid.For(nameof(DayPlanStay.Berth), ErrorTexts.UnknownBerth);

    /// <summary>Returns the saved calls in the order of their stays.</summary>
    public async Task<Result<List<CallResponse>>> SaveAsync(IReadOnlyList<DayPlanStay> stays, CancellationToken cancellationToken)
    {
        var berths = await harbour.BerthsAsync(cancellationToken);
        if (stays.Any(stay => berths.All(berth => berth.Code != stay.Berth)))
        {
            return UnknownBerth;
        }

        await using var change = await db.BeginHarbourChangeAsync(cancellationToken);
        var ids = stays.Select(stay => stay.CallId).ToList();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId))
            .ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count < stays.Count)
        {
            return new Failure.NotFound(ErrorTexts.UnknownCall);
        }

        if (stays.Any(stay => !calls[stay.CallId].CanChange(stay.ExpectedRevision)))
        {
            return new Failure.Conflict(ErrorTexts.StaleCall);
        }

        var broken = await BrokenRulesAsync(stays, calls, cancellationToken);
        if (broken.Count > 0)
        {
            return new Failure.RulesBroken(broken);
        }

        var now = clock.GetUtcNow();
        foreach (var stay in stays)
        {
            calls[stay.CallId].Plan(stay.Berth, stay.Arrival, now);
        }

        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return stays.Select(stay => CallResponse.From(calls[stay.CallId])).ToList();
    }

    /// <summary>Checks every stay in the harbour as it will be with all of them in place.</summary>
    private async Task<List<string>> BrokenRulesAsync(
        IReadOnlyList<DayPlanStay> stays,
        Dictionary<Guid, ShipCall> calls,
        CancellationToken cancellationToken)
    {
        var visits = calls.ToDictionary(call => call.Key, call => call.Value.ToVisit());
        var state = await harbour.StateForArrivalsAsync(
            stays.Min(stay => stay.Arrival),
            stays.Max(stay => stay.Arrival),
            visits.Values.Max(visit => visit.Stay),
            cancellationToken);
        var added = stays.Select(stay => new PlannedStay(stay.CallId, stay.Berth, stay.Arrival, visits[stay.CallId].Stay));
        var planned = state with
        {
            PlannedStays = [.. state.PlannedStays.Where(stay => !calls.ContainsKey(stay.CallId)), .. added],
        };
        return [.. stays.SelectMany(stay => planner.Check(planned, visits[stay.CallId], stay.Berth, stay.Arrival)).Distinct()];
    }
}
