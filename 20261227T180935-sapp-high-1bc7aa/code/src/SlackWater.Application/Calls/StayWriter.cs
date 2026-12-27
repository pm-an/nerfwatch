using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record NewStay(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);

/// <summary>Saves stays together: all of them when the harbour allows it, otherwise none.</summary>
public sealed class StayWriter(IHarbourDb db, IVisitPlanner planner, TimeProvider time)
{
    public Task<Result<IReadOnlyList<CallResponse>>> SaveAsync(IReadOnlyList<NewStay> stays, CancellationToken cancellationToken) =>
        db.ChangeAsync(() => CheckAndSaveAsync(stays, cancellationToken), cancellationToken);

    private async Task<Result<IReadOnlyList<CallResponse>>> CheckAndSaveAsync(IReadOnlyList<NewStay> stays, CancellationToken cancellationToken)
    {
        var ids = stays.Select(stay => stay.CallId).ToList();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId)).ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count < stays.Count)
        {
            return new Failed<IReadOnlyList<CallResponse>>(new NotFound(ErrorTexts.UnknownCall));
        }

        if (stays.Select(stay => RevisionCheck.Conflict(calls[stay.CallId], stay.ExpectedRevision)).FirstOrDefault(conflict => conflict is not null) is { } conflict)
        {
            return new Failed<IReadOnlyList<CallResponse>>(conflict);
        }

        var violations = HarbourTraffic.Check(
            planner,
            await db.ReadStateAsync(cancellationToken),
            [.. calls.Values.Select(call => call.ToVisit())],
            [.. stays.Select(stay => new PlannedStay(stay.CallId, stay.Berth, stay.Arrival, calls[stay.CallId].Stay))]);
        if (violations.Count > 0)
        {
            return new Failed<IReadOnlyList<CallResponse>>(new RulesBroken(violations));
        }

        var now = time.GetUtcNow();
        foreach (var stay in stays)
        {
            db.Record(calls[stay.CallId].Plan(stay.Berth, stay.Arrival, now));
        }

        await db.SaveChangesAsync(cancellationToken);
        return new Success<IReadOnlyList<CallResponse>>([.. stays.Select(stay => CallResponse.Of(calls[stay.CallId]))]);
    }
}
