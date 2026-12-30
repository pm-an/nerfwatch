using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.DayPlans;

/// <summary>Saves stays for one call or for many: all of them or none.</summary>
public sealed class StayWriter(ISlackWaterDb db, IVisitPlanner planner, TimeProvider clock)
{
    /// <returns>The saved calls in the order of the stays.</returns>
    public async Task<Result<List<CallResponse>>> SaveAsync(IReadOnlyList<DayPlanStay> stays, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginHarbourTransactionAsync(cancellationToken);
        var ids = stays.Select(stay => stay.CallId).ToList();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId)).ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (Refusal(stays, calls) is { } refusal)
        {
            return refusal;
        }

        var harbour = await LoadWithAsync(stays, calls, cancellationToken);
        var violations = stays
            .SelectMany(stay => planner.Check(harbour, calls[stay.CallId].ToVisit(), stay.Berth, stay.Arrival))
            .Distinct()
            .ToList();
        if (violations.Count > 0)
        {
            return Failure.Rejected(violations);
        }

        var now = clock.GetUtcNow();
        foreach (var stay in stays)
        {
            calls[stay.CallId].Plan(stay.Berth, stay.Arrival, HarbourCalendar.RulesAt(harbour.Rules, stay.Arrival).Transit, now);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return stays.Select(stay => CallResponse.From(calls[stay.CallId])).ToList();
    }

    private static Failure? Refusal(IReadOnlyList<DayPlanStay> stays, Dictionary<Guid, ShipCall> calls)
    {
        if (calls.Count < stays.Count)
        {
            return Failure.NotFound();
        }

        if (calls.Values.Any(call => call.Status == CallStatus.Cancelled))
        {
            return Failure.Conflict(ErrorTexts.Cancelled);
        }

        return stays.Any(stay => calls[stay.CallId].Revision != stay.ExpectedRevision)
            ? Failure.Conflict(ErrorTexts.StaleRevision)
            : null;
    }

    /// <summary>The harbour as it will be with all the sent stays in place.</summary>
    private async Task<HarbourState> LoadWithAsync(
        IReadOnlyList<DayPlanStay> stays, Dictionary<Guid, ShipCall> calls, CancellationToken cancellationToken)
    {
        var sent = stays.Select(stay => new PlannedStay(stay.CallId, stay.Berth, stay.Arrival, calls[stay.CallId].Stay)).ToList();
        var harbour = await db.LoadHarbourAsync(
            sent.Min(stay => stay.Arrival),
            sent.Max(stay => HarbourCalendar.Shift(stay.Arrival, stay.Stay)),
            cancellationToken);
        return harbour with { PlannedStays = [.. harbour.PlannedStays.Where(stay => !calls.ContainsKey(stay.CallId)), .. sent] };
    }
}
