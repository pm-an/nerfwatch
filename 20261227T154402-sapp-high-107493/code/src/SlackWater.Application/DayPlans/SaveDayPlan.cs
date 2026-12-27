using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay> Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

internal sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator()
    {
        RuleFor(command => command.Stays).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(stays => stays.All(stay => stay is not null)).WithMessage(ErrorTexts.EmptyStay)
            .Must(stays => stays.DistinctBy(stay => stay.CallId).Count() == stays.Count)
            .WithMessage(ErrorTexts.RepeatedCall);
    }
}

public sealed class SaveDayPlanHandler(
    ISlackWaterDb db,
    IValidator<SaveDayPlanCommand> validator,
    HarbourReader harbour,
    IVisitPlanner planner,
    CallJournal journal)
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(
        SaveDayPlanCommand command,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Failures.Invalid(validation);
        }

        return await db.RunExclusivelyAsync(() => SaveAsync(command.Stays, cancellationToken), cancellationToken);
    }

    private async Task<Result<SaveDayPlanResponse>> SaveAsync(
        IReadOnlyList<DayPlanStay> stays,
        CancellationToken cancellationToken)
    {
        var berths = await db.Berths.Select(berth => berth.Code).ToListAsync(cancellationToken);
        if (stays.Any(stay => !berths.Contains(stay.Berth)))
        {
            return Failures.Invalid(nameof(SaveDayPlanCommand.Stays), ErrorTexts.UnknownBerth);
        }

        var ids = stays.Select(stay => stay.CallId).ToList();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId))
            .ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count != stays.Count)
        {
            return Failures.NotFound();
        }

        if (stays.Any(stay => !calls[stay.CallId].CanChangeFrom(stay.ExpectedRevision)))
        {
            return Failures.Conflict();
        }

        var violations = await ViolationsAsync(stays, calls, cancellationToken);
        if (violations.Count > 0)
        {
            return Failures.RuleBroken(violations);
        }

        foreach (var stay in stays)
        {
            var call = calls[stay.CallId];
            journal.Record(call, call.Plan(stay.Berth, stay.Arrival));
        }

        await db.SaveChangesAsync(cancellationToken);
        return new SaveDayPlanResponse([.. stays.Select(stay => CallResponse.From(calls[stay.CallId]))]);
    }

    /// <summary>Checks every sent stay on the harbour as it will be with all of them in place.</summary>
    private async Task<List<string>> ViolationsAsync(
        IReadOnlyList<DayPlanStay> stays,
        Dictionary<Guid, ShipCall> calls,
        CancellationToken cancellationToken)
    {
        PlannedStay[] sent = [.. stays.Select(stay => new PlannedStay(
            stay.CallId, stay.Berth, stay.Arrival, calls[stay.CallId].ToVisit().Stay))];
        var state = await harbour.ReadAsync(
            sent.Min(stay => stay.Arrival),
            sent.Max(stay => stay.Arrival.Shift(stay.Stay)),
            cancellationToken);
        var future = state with
        {
            PlannedStays = [.. state.PlannedStays.Where(stay => !calls.ContainsKey(stay.CallId)), .. sent],
        };

        return [.. sent
            .SelectMany(stay => planner.Check(future, calls[stay.CallId].ToVisit(), stay.BerthCode, stay.Arrival))
            .Distinct()];
    }
}
