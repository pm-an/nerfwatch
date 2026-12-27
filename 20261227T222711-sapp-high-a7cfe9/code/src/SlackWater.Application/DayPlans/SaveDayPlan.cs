using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay> Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

public sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator(IHarbourDbContext db)
    {
        RuleFor(command => command.Stays).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(stays => stays.All(stay => stay is not null)).WithMessage(ErrorTexts.EmptyStay)
            .Must(stays => stays.DistinctBy(stay => stay.CallId).Count() == stays.Count).WithMessage(ErrorTexts.SameCallTwice)
            .MustAsync(async (stays, cancellationToken) =>
            {
                var codes = await db.BerthCodesAsync(cancellationToken);
                return stays.All(stay => codes.Contains(stay.Berth));
            }).WithMessage(ErrorTexts.UnknownBerth);
    }
}

public sealed class SaveDayPlanHandler(
    IValidator<SaveDayPlanCommand> validator,
    IHarbourDbContext db,
    HarbourReader harbour,
    IVisitPlanner planner,
    CallJournal journal)
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        return validation.IsValid
            ? await db.WithPlanLockAsync(() => SaveAsync(command.Stays, cancellationToken), cancellationToken)
            : validation.ToFailure();
    }

    private async Task<Result<SaveDayPlanResponse>> SaveAsync(
        IReadOnlyList<DayPlanStay> stays, CancellationToken cancellationToken)
    {
        var ids = stays.Select(stay => stay.CallId).ToList();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId))
            .ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (Refuse(stays, calls) is { } refusal)
        {
            return refusal;
        }

        var violations = await CheckAsync(stays, calls, cancellationToken);
        if (violations.Count > 0)
        {
            return new Failure.Rejected(violations);
        }

        foreach (var stay in stays)
        {
            var call = calls[stay.CallId];
            journal.Record(call, call.Plan(stay.Berth, stay.Arrival));
        }

        await db.SaveChangesAsync(cancellationToken);
        return new SaveDayPlanResponse([.. stays.Select(stay => CallResponse.From(calls[stay.CallId]))]);
    }

    /// <summary>An unknown call counts before an old revision, whichever stay comes first.</summary>
    private static Failure? Refuse(IReadOnlyList<DayPlanStay> stays, Dictionary<Guid, ShipCall> calls)
    {
        var refusals = stays
            .Select(stay => CallRules.RefuseChange(calls.GetValueOrDefault(stay.CallId), stay.ExpectedRevision))
            .OfType<Failure>()
            .ToList();
        return refusals.Find(refusal => refusal is Failure.NotFound) ?? refusals.FirstOrDefault();
    }

    /// <summary>Checks every sent stay with all of them in place of their earlier plans.</summary>
    private async Task<IReadOnlyList<string>> CheckAsync(
        IReadOnlyList<DayPlanStay> stays, Dictionary<Guid, ShipCall> calls, CancellationToken cancellationToken)
    {
        PlannedStay[] sent =
        [
            .. stays.Select(stay => new PlannedStay(
                stay.CallId, stay.Berth, stay.Arrival, calls[stay.CallId].ToVisit().Stay)),
        ];
        var state = await harbour.ForStaysAsync(
            sent.Min(stay => stay.Arrival), sent.Max(stay => stay.Arrival.Shift(stay.Stay)), cancellationToken);
        state = state with { PlannedStays = [.. state.PlannedStays.Where(stay => !calls.ContainsKey(stay.CallId)), .. sent] };
        return
        [
            .. sent.SelectMany(stay => planner.Check(state, calls[stay.CallId].ToVisit(), stay.BerthCode, stay.Arrival)).Distinct(),
        ];
    }
}
