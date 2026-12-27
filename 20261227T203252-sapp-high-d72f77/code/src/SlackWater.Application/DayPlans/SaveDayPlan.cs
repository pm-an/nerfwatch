using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay> Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

internal sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator(ISlackWaterDb db)
    {
        RuleFor(command => command.Stays)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(stays => stays.All(stay => stay is not null)).WithMessage(ErrorMessages.EmptyStay)
            .Must(stays => stays.DistinctBy(stay => stay.CallId).Count() == stays.Count).WithMessage(ErrorMessages.RepeatedCall);
        RuleFor(command => command.Stays.Select(stay => stay.Berth))
            .KnownBerths(db)
            .OverridePropertyName(nameof(SaveDayPlanCommand.Stays))
            .When(command => command.Stays.All(stay => stay is not null));
    }
}

public sealed class SaveDayPlanHandler(
    ISlackWaterDb db,
    HarbourReader harbour,
    IVisitPlanner planner,
    IValidator<SaveDayPlanCommand> validator,
    TimeProvider clock)
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Failure.Invalid(validation);
        }

        await using var change = await db.BeginPlanChangeAsync(cancellationToken);
        var ids = command.Stays.Select(stay => stay.CallId).ToArray();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId)).ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count < ids.Length)
        {
            return Failure.NotFound();
        }

        if (!command.Stays.All(stay => calls[stay.CallId].CanChange(stay.ExpectedRevision)))
        {
            return Failure.Conflict();
        }

        var violations = await CheckAsync(command.Stays, calls, cancellationToken);
        if (violations.Length > 0)
        {
            return Failure.BrokenRules(violations);
        }

        var now = clock.GetUtcNow();
        foreach (var stay in command.Stays)
        {
            var call = calls[stay.CallId];
            db.Record(call, call.Plan(stay.Berth, stay.Arrival), now);
        }

        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return new SaveDayPlanResponse([.. ids.Select(id => CallResponse.From(calls[id]))]);
    }

    /// <summary>Checks every sent stay against the harbour as it will be with all of them in place.</summary>
    private async Task<string[]> CheckAsync(
        IReadOnlyList<DayPlanStay> stays,
        Dictionary<Guid, ShipCall> calls,
        CancellationToken cancellationToken)
    {
        var state = await harbour.ReadAsync(
            stays.Min(stay => stay.Arrival),
            stays.Max(stay => stay.Arrival),
            calls.Values.Max(call => call.Stay),
            calls.Keys,
            cancellationToken);
        var sent = stays.Select(stay => new PlannedStay(stay.CallId, stay.Berth, stay.Arrival, calls[stay.CallId].Stay));
        var planned = state with { PlannedStays = [.. state.PlannedStays, .. sent] };
        return [.. stays.SelectMany(stay => planner.Check(planned, calls[stay.CallId].ToVisit(), stay.Berth, stay.Arrival)).Distinct()];
    }
}
