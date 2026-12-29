using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

/// <summary>Saves stays of different calls, all of them or none.</summary>
public sealed class PlanSaver(IHarbourDb db, HarbourReader reader, IVisitPlanner planner, ChangeRecorder recorder)
{
    public async Task<Result<SaveDayPlanResponse>> SaveAsync(
        IReadOnlyList<DayPlanStay> stays, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginHarbourChangeAsync(cancellationToken);
        var ids = stays.Select(stay => stay.CallId).ToArray();
        var calls = await db.Calls
            .Where(call => ids.Contains(call.PublicId))
            .ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count < ids.Length)
        {
            return Failure.UnknownCall();
        }

        if (stays.Any(stay => !calls[stay.CallId].CanChangeFrom(stay.ExpectedRevision)))
        {
            return Failure.StaleCall();
        }

        var state = await HarbourWithAsync(stays, calls, cancellationToken);
        var violations = stays
            .SelectMany(stay => planner.Check(state, calls[stay.CallId].ToVisit(), stay.Berth, stay.Arrival))
            .Distinct()
            .ToArray();
        if (violations.Length > 0)
        {
            return Failure.RulesBroken(violations);
        }

        Apply(stays, calls, state.Rules);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new SaveDayPlanResponse([.. stays.Select(stay => CallResponse.From(calls[stay.CallId]))]);
    }

    // The rules are checked on the harbour as it will be, so that calls may swap places.
    private async Task<HarbourState> HarbourWithAsync(
        IReadOnlyList<DayPlanStay> stays,
        Dictionary<Guid, ShipCall> calls,
        CancellationToken cancellationToken)
    {
        var state = await reader.StateAsync(
            stays.Min(stay => stay.Arrival),
            stays.Max(stay => stay.Arrival),
            calls.Values.Max(call => call.Stay),
            cancellationToken);
        return state with
        {
            PlannedStays =
            [
                .. state.PlannedStays.Where(planned => !calls.ContainsKey(planned.CallId)),
                .. stays.Select(stay => new PlannedStay(stay.CallId, stay.Berth, stay.Arrival, calls[stay.CallId].Stay)),
            ],
        };
    }

    private void Apply(
        IReadOnlyList<DayPlanStay> stays, Dictionary<Guid, ShipCall> calls, IReadOnlyList<HarbourRules> rules)
    {
        foreach (var stay in stays)
        {
            var call = calls[stay.CallId];
            var transit = RuleVersions.InForce(rules, stay.Arrival.UtcTicks).Transit;
            var kind = call.Plan(stay.Berth, stay.Arrival, transit);
            recorder.Record(call, kind, $"Berth {stay.Berth}, arrival {stay.Arrival:u}");
        }
    }
}
