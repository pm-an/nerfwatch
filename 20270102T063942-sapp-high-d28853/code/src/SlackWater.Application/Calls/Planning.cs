using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Application.DayPlans;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

/// <summary>Saves stays, all or none: one for a single plan, several for a day plan.</summary>
public sealed class Planning(ISlackWaterDb db, HarbourReader harbour, ChangeLog changes, IVisitPlanner planner)
{
    public async Task<Result<IReadOnlyList<CallResponse>>> SaveAsync(
        IReadOnlyList<DayPlanStay> stays, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(stays);
        var codes = stays.Select(stay => stay.Berth).Distinct().ToArray();
        if (await db.Berths.CountAsync(berth => codes.Contains(berth.Code), cancellationToken) != codes.Length)
        {
            return Failure.Invalid(ErrorTexts.UnknownBerth);
        }

        await using var change = await db.BeginChangeAsync(cancellationToken);
        var ids = stays.Select(stay => stay.CallId).ToArray();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId))
            .ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (Refusal(stays, calls) is { } refused)
        {
            return refused;
        }

        var broken = await ViolationsAsync(stays, calls, cancellationToken);
        if (broken.Count > 0)
        {
            return Failure.Rejected(broken);
        }

        var saved = stays.Select(stay => Apply(stay, calls[stay.CallId])).ToArray();
        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return saved;
    }

    private static Failure? Refusal(IReadOnlyList<DayPlanStay> stays, Dictionary<Guid, ShipCall> calls)
    {
        if (!stays.All(stay => calls.ContainsKey(stay.CallId)))
        {
            return Failure.NotFound(ErrorTexts.CallNotFound);
        }

        var stale = stays.Any(stay => calls[stay.CallId] is var call
            && (call.Status == CallStatus.Cancelled || call.Revision != stay.ExpectedRevision));
        return stale ? Failure.Conflict(ErrorTexts.CallChanged) : null;
    }

    /// <summary>Checks every stay on the harbour as it will be with all of them in place.</summary>
    private async Task<IReadOnlyList<string>> ViolationsAsync(
        IReadOnlyList<DayPlanStay> stays, Dictionary<Guid, ShipCall> calls, CancellationToken cancellationToken)
    {
        var added = stays
            .Select(stay => new PlannedStay(stay.CallId, stay.Berth, stay.Arrival.ToUniversalTime(), calls[stay.CallId].Stay))
            .ToArray();
        var state = await harbour.ReadAsync(
            added.Min(stay => stay.Arrival), added.Max(stay => stay.Arrival.Shift(stay.Stay)), cancellationToken);
        var after = state with
        {
            PlannedStays = [.. state.PlannedStays.Where(stay => !calls.ContainsKey(stay.CallId)), .. added],
        };

        return [.. added
            .SelectMany(stay => planner.Check(after, calls[stay.CallId].ToVisit(), stay.BerthCode, stay.Arrival))
            .Distinct()];
    }

    private CallResponse Apply(DayPlanStay stay, ShipCall call)
    {
        var arrival = stay.Arrival.ToUniversalTime();
        var planAgain = call.Plan(stay.Berth, arrival);
        var kind = planAgain ? CallEventKind.Replanned : CallEventKind.Planned;
        changes.Record(call, kind, EventTexts.Planned(stay.Berth, arrival));
        return CallResponse.From(call);
    }
}
