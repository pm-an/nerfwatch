using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Planning;

/// <summary>Saves stays together: all of them, or none when one is refused.</summary>
internal sealed class StaySaver(
    ISlackWaterDb db, HarbourReader harbour, IVisitPlanner planner, CallJournal journal, TimeProvider clock)
{
    public Task<Result<IReadOnlyList<CallResponse>>> SaveAsync(
        IReadOnlyList<DayPlanStay> stays, CancellationToken cancellationToken) =>
        db.ChangeHarbourAsync(token => SaveInTurnAsync(stays, token), cancellationToken);

    private async Task<Result<IReadOnlyList<CallResponse>>> SaveInTurnAsync(
        IReadOnlyList<DayPlanStay> stays, CancellationToken cancellationToken)
    {
        var ids = stays.Select(stay => stay.CallId).ToList();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId)).ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count < ids.Count)
        {
            return new UnknownCall();
        }

        var changes = stays.Select(stay => new Change(calls[stay.CallId], stay)).ToList();
        if (changes.Select(change => change.Call.RefusesChange(change.Stay.ExpectedRevision)).FirstOrDefault(refusal => refusal is not null) is { } refused)
        {
            return refused;
        }

        var broken = await BrokenRulesAsync(changes, cancellationToken);
        if (broken.Count > 0)
        {
            return new BrokenRules(broken);
        }

        var now = clock.GetUtcNow();
        foreach (var change in changes)
        {
            journal.Record(change.Call.PlanAt(change.Slot, now));
        }

        await db.SaveChangesAsync(cancellationToken);
        return changes.ConvertAll(change => CallResponse.From(change.Call));
    }

    /// <summary>Judges every stay in the harbour as it will be with all of them in place.</summary>
    private async Task<IReadOnlyList<string>> BrokenRulesAsync(List<Change> changes, CancellationToken cancellationToken)
    {
        var before = await harbour.StateAsync(
            changes.Min(change => change.Stay.Arrival),
            changes.Max(change => change.Stay.Arrival),
            changes.Max(change => change.Visit.Stay),
            cancellationToken);
        var moved = changes.Select(change => change.Stay.CallId).ToHashSet();
        var after = before with
        {
            PlannedStays =
            [
                .. before.PlannedStays.Where(stay => !moved.Contains(stay.CallId)),
                .. changes.Select(change => new PlannedStay(change.Stay.CallId, change.Stay.Berth, change.Stay.Arrival, change.Visit.Stay)),
            ],
        };
        return
        [
            .. changes
                .SelectMany(change => planner.Check(after, change.Visit, change.Stay.Berth, change.Stay.Arrival))
                .Distinct(),
        ];
    }

    private sealed record Change(ShipCall Call, DayPlanStay Stay)
    {
        public Visit Visit { get; } = Call.ToVisit();

        public Slot Slot => new(Stay.Berth, Stay.Arrival);
    }
}
