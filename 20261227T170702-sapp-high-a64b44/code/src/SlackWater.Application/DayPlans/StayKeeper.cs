using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.DayPlans;

/// <summary>Saves stays together or not at all. One stay is a day plan with a single line.</summary>
internal sealed class StayKeeper(IHarbourDb db, HarbourReader harbour, IVisitPlanner planner)
{
    /// <summary>The saved calls in the order of the stays.</summary>
    public async Task<Result<CallResponse[]>> SaveAsync(
        IReadOnlyList<DayPlanStay> stays, string notFoundText, CancellationToken cancellationToken)
    {
        await using var change = await db.BeginPlanChangeAsync(cancellationToken);
        var ids = stays.Select(stay => stay.CallId).ToArray();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId)).ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count < ids.Length)
        {
            return new Failure.NotFound(notFoundText);
        }

        if (stays.Any(stay => !calls[stay.CallId].Accepts(stay.ExpectedRevision)))
        {
            return new Failure.Conflict(ErrorTexts.CallChanged);
        }

        var codes = BrokenRules(await harbour.ReadAsync(cancellationToken), stays, calls);
        if (codes.Length > 0)
        {
            return new Failure.BrokenRules(codes);
        }

        foreach (var stay in stays)
        {
            calls[stay.CallId].Plan(stay.Berth, stay.Arrival);
        }

        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return stays.Select(stay => CallResponse.From(calls[stay.CallId])).ToArray();
    }

    /// <summary>The rules that are broken when all stays are in place, each once.</summary>
    private string[] BrokenRules(HarbourState now, IReadOnlyList<DayPlanStay> stays, Dictionary<Guid, ShipCall> calls)
    {
        var planned = now with
        {
            PlannedStays =
            [
                .. now.PlannedStays.Where(stay => !calls.ContainsKey(stay.CallId)),
                .. stays.Select(stay => new PlannedStay(stay.CallId, stay.Berth, stay.Arrival, calls[stay.CallId].Visit.Stay)),
            ],
        };
        return [.. stays.SelectMany(stay => planner.Check(planned, calls[stay.CallId].Visit, stay.Berth, stay.Arrival)).Distinct()];
    }
}
