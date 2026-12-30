using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

/// <summary>Saves a set of stays, all of them or none.</summary>
internal sealed class StayWriter(IHarbourDb db, IVisitPlanner planner, TimeProvider clock)
{
    public Task<Result<IReadOnlyList<CallResponse>>> SaveAsync(
        IReadOnlyList<DayPlanStay> stays,
        CancellationToken cancellationToken) =>
        db.ChangePlansAsync(token => CheckAndSaveAsync(stays, token), cancellationToken);

    private async Task<Result<IReadOnlyList<CallResponse>>> CheckAndSaveAsync(
        IReadOnlyList<DayPlanStay> stays,
        CancellationToken cancellationToken)
    {
        Guid[] ids = [.. stays.Select(stay => stay.CallId)];
        var state = await db.LoadStateAsync(ids, cancellationToken);
        if (stays.Any(stay => state.Berths.All(berth => berth.Code != stay.Berth)))
        {
            return new Failure.Invalid(
                new Dictionary<string, string[]> { [nameof(DayPlanStay.Berth)] = [ErrorTexts.BerthUnknown] });
        }

        var calls = await db.Calls.Where(call => ids.Contains(call.Id)).ToDictionaryAsync(call => call.Id, cancellationToken);
        if (calls.Count < stays.Count)
        {
            return new Failure.NotFound(ErrorTexts.CallUnknown);
        }

        if (stays.Any(stay => !calls[stay.CallId].CanChange(stay.ExpectedRevision)))
        {
            return new Failure.Conflict(ErrorTexts.CallChanged);
        }

        var slots = stays.ToDictionary(stay => stay.CallId, stay => new Slot(stay.Berth, stay.Arrival));
        var broken = planner.CheckTogether(state, [.. ids.Select(id => (calls[id].ToVisit(), slots[id]))]);
        if (broken.Count > 0)
        {
            return new Failure.BrokenRules(broken);
        }

        var now = clock.GetUtcNow();
        Array.ForEach(ids, id => calls[id].Plan(slots[id], now));
        await db.SaveChangesAsync(cancellationToken);
        return ids.Select(id => CallResponse.From(calls[id])).ToArray();
    }
}
