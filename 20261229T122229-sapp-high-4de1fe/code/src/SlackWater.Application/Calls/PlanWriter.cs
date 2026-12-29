using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record RequestedStay(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

/// <summary>Saves all the requested stays or none, after the checks in the order 400, 404, 409, 422.</summary>
public sealed class PlanWriter(IHarbourStore store, HarbourReader reader, IVisitPlanner planner, CallJournal journal)
{
    public async Task<Result<IReadOnlyList<CallResponse>>> SaveAsync(
        IReadOnlyList<RequestedStay> stays, CancellationToken cancellationToken)
    {
        await using var transaction = await store.BeginExclusiveAsync(cancellationToken);

        var berths = stays.Select(stay => stay.Berth).Distinct().ToList();
        if (await store.Berths.CountAsync(berth => berths.Contains(berth.Code), cancellationToken) != berths.Count)
        {
            return new Failure(FailureKind.Invalid, Messages.UnknownBerth);
        }

        var ids = stays.Select(stay => stay.CallId).ToList();
        var calls = await store.Calls.Where(call => ids.Contains(call.PublicId))
            .ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count != ids.Count)
        {
            return Failure.NotFound();
        }

        if (Conflict(stays, calls) is { } conflict)
        {
            return conflict;
        }

        var violations = await ViolationsAsync(stays, calls, cancellationToken);
        if (violations.Count > 0)
        {
            return Failure.RulesBroken(violations);
        }

        foreach (var stay in stays)
        {
            Apply(calls[stay.CallId], stay);
        }

        await store.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result(stays, calls);
    }

    private static Result<IReadOnlyList<CallResponse>> Result(
        IReadOnlyList<RequestedStay> stays, Dictionary<Guid, CallEntity> calls) =>
        stays.Select(stay => CallResponse.From(calls[stay.CallId])).ToList();

    private static Failure? Conflict(IReadOnlyList<RequestedStay> stays, Dictionary<Guid, CallEntity> calls)
    {
        if (stays.Any(stay => calls[stay.CallId].Revision != stay.ExpectedRevision))
        {
            return Failure.Conflict(Messages.StaleRevision);
        }

        return calls.Values.Any(call => call.Status == CallStatus.Cancelled) ? Failure.Conflict(Messages.CancelledCall) : null;
    }

    // Every sent stay is judged in the harbour as it will be with all of them in place.
    private async Task<IReadOnlyList<string>> ViolationsAsync(
        IReadOnlyList<RequestedStay> stays, Dictionary<Guid, CallEntity> calls, CancellationToken cancellationToken)
    {
        var first = stays.Min(stay => stay.Arrival);
        var last = stays.Max(stay => stay.Arrival.Shift(calls[stay.CallId].Stay));
        var state = await reader.StateAsync(first, last, cancellationToken);
        var sent = stays.Select(stay => new PlannedStay(stay.CallId, stay.Berth, stay.Arrival, calls[stay.CallId].Stay));
        state = state with { PlannedStays = [.. state.PlannedStays.Where(other => !calls.ContainsKey(other.CallId)), .. sent] };

        return
        [
            .. stays.SelectMany(stay => planner.Check(state, calls[stay.CallId].ToVisit(), stay.Berth, stay.Arrival)).Distinct(),
        ];
    }

    private void Apply(CallEntity call, RequestedStay stay)
    {
        var kind = call.Status == CallStatus.Waiting ? CallEventKind.Planned : CallEventKind.Replanned;
        call.Plan(stay.Berth, stay.Arrival);
        journal.Record(call, kind, EventDetails.Planned(stay.Berth, stay.Arrival));
    }
}
