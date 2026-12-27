using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

/// <summary>Saves stays as a whole: every one of them keeps the rules with all others in place, or none is saved.</summary>
internal sealed class StaySaver(IHarbourStore store, IVisitPlanner planner, TimeProvider clock)
{
    public Task<Result<IReadOnlyList<CallResponse>>> SaveAsync(IReadOnlyList<DayPlanStay> stays, CancellationToken cancellationToken) =>
        store.ChangeAsync(token => PlanAsync(stays, token), cancellationToken);

    private async Task<Result<IReadOnlyList<CallResponse>>> PlanAsync(IReadOnlyList<DayPlanStay> stays, CancellationToken cancellationToken)
    {
        var berths = await store.Berths.Select(berth => berth.Code).ToListAsync(cancellationToken);
        if (stays.Any(stay => !berths.Contains(stay.Berth)))
        {
            return new InvalidInput(new Dictionary<string, string[]> { [nameof(DayPlanStay.Berth)] = [ErrorTexts.UnknownBerth] });
        }

        var ids = stays.Select(stay => stay.CallId).ToArray();
        var calls = await store.Calls.Where(call => ids.Contains(call.PublicId))
            .ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count < stays.Count)
        {
            return new NotFound(ErrorTexts.CallNotFound);
        }

        if (stays.Select(stay => calls[stay.CallId].ConflictWith(stay.ExpectedRevision)).FirstOrDefault(found => found is not null) is { } conflict)
        {
            return conflict;
        }

        var violations = await ViolationsAsync(stays, calls, cancellationToken);
        if (violations.Length > 0)
        {
            return new BrokenRules(violations);
        }

        var now = clock.GetUtcNow();
        foreach (var stay in stays)
        {
            calls[stay.CallId].Plan(new Slot(stay.Berth, stay.Arrival), now);
        }

        return stays.Select(stay => CallResponse.From(calls[stay.CallId])).ToArray();
    }

    private async Task<string[]> ViolationsAsync(
        IReadOnlyList<DayPlanStay> stays, Dictionary<Guid, ShipCall> calls, CancellationToken cancellationToken)
    {
        var sent = stays.Select(stay => new PlannedStay(stay.CallId, stay.Berth, stay.Arrival, calls[stay.CallId].Stay)).ToArray();
        var state = await store.ReadStateAsync(
            sent.Min(stay => stay.Arrival), sent.Max(stay => stay.Arrival.AddWithinCalendar(stay.Stay)), cancellationToken);
        var planned = state with
        {
            PlannedStays = [.. state.PlannedStays.Where(stay => !calls.ContainsKey(stay.CallId)), .. sent],
        };
        return [.. sent
            .SelectMany(stay => planner.Check(planned, calls[stay.CallId].ToVisit(), stay.BerthCode, stay.Arrival))
            .Distinct()];
    }
}
