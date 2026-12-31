using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Harbours;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

/// <summary>Saves planned stays, all of them or none.</summary>
internal sealed class StayWriter(IHarbourDb db, IVisitPlanner planner, TimeProvider time)
{
    public async Task<Result<IReadOnlyList<CallResponse>>> SaveAsync(IReadOnlyList<DayPlanStay> stays, CancellationToken cancellationToken)
    {
        await using var change = await db.BeginHarbourChangeAsync(cancellationToken);
        var ids = stays.Select(stay => stay.CallId).ToArray();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId)).ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count < stays.Count)
        {
            return new Failure.UnknownCall();
        }

        var refusal = stays.Select(stay => calls[stay.CallId].RefusalOf(stay.ExpectedRevision)).FirstOrDefault(refusal => refusal is not null);
        if (refusal is not null)
        {
            return refusal;
        }

        var broken = await FindBrokenRulesAsync(stays, calls, cancellationToken);
        if (broken.Count > 0)
        {
            return new Failure.BrokenRules(broken);
        }

        var now = time.GetUtcNow();
        foreach (var stay in stays)
        {
            calls[stay.CallId].PlanAt(new Slot(stay.Berth, stay.Arrival), now);
        }

        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return stays.Select(stay => CallResponse.Of(calls[stay.CallId])).ToList();
    }

    private async Task<IReadOnlyList<string>> FindBrokenRulesAsync(
        IReadOnlyList<DayPlanStay> stays,
        Dictionary<Guid, ShipCall> calls,
        CancellationToken cancellationToken)
    {
        var visits = calls.ToDictionary(entry => entry.Key, entry => entry.Value.ToVisit());
        var planned = stays.Select(stay => new PlannedStay(stay.CallId, stay.Berth, stay.Arrival, visits[stay.CallId].Stay)).ToList();
        var period = new Period(planned.Min(stay => stay.Arrival), planned.Max(stay => stay.Arrival.Shift(stay.Stay)));
        var harbour = (await db.ReadStateAsync(period, cancellationToken)).WithStays(planned);
        return [.. planned.SelectMany(stay => planner.Check(harbour, visits[stay.CallId], stay.BerthCode, stay.Arrival)).Distinct()];
    }
}
