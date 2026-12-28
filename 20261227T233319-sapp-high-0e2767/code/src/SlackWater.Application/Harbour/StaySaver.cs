using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Harbour;

/// <summary>Saves stays together: all of them, or none when one is not allowed.</summary>
internal sealed class StaySaver(ISlackWaterDb db, HarbourReader harbour, IVisitPlanner planner, TimeProvider clock)
{
    /// <summary>The saved calls in the order of the stays.</summary>
    public async Task<Result<IReadOnlyList<CallResponse>>> SaveAsync(
        IReadOnlyList<RequestedStay> stays,
        CancellationToken cancellationToken)
    {
        await using var change = await db.BeginHarbourChangeAsync(cancellationToken);
        var ids = stays.Select(stay => stay.CallId).ToList();
        var calls = await db.Calls
            .Where(call => ids.Contains(call.PublicId))
            .ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count < stays.Count)
        {
            return new UnknownCall();
        }

        if (stays.Any(stay => !calls[stay.CallId].CanChange(stay.ExpectedRevision)))
        {
            return new OutdatedCall();
        }

        var violations = await FindViolationsAsync(stays, calls, cancellationToken);
        if (violations.Count > 0)
        {
            return new BrokenRules(violations);
        }

        foreach (var stay in stays)
        {
            calls[stay.CallId].Plan(stay.Slot, clock.GetUtcNow());
        }

        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return stays.Select(stay => CallResponse.Of(calls[stay.CallId])).ToList();
    }

    /// <summary>Checks every stay in the harbour as it will be with all of them in place.</summary>
    private async Task<List<string>> FindViolationsAsync(
        IReadOnlyList<RequestedStay> stays,
        Dictionary<Guid, ShipCall> calls,
        CancellationToken cancellationToken)
    {
        var planned = stays
            .Select(stay => (stay.Slot, Visit: calls[stay.CallId].ToVisit()))
            .ToList();
        var period = new Period(
            planned.Min(stay => stay.Slot.Arrival),
            planned.Max(stay => stay.Slot.Arrival + stay.Visit.Stay));
        var state = await harbour.ReadStateAsync(period, cancellationToken);
        var after = state with
        {
            PlannedStays =
            [
                .. state.PlannedStays.Where(stay => !calls.ContainsKey(stay.CallId)),
                .. planned.Select(stay => new PlannedStay(stay.Visit.CallId, stay.Slot.BerthCode, stay.Slot.Arrival, stay.Visit.Stay)),
            ],
        };
        return planned
            .SelectMany(stay => planner.Check(after, stay.Visit, stay.Slot.BerthCode, stay.Slot.Arrival))
            .Distinct()
            .ToList();
    }
}
