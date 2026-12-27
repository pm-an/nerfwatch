using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Application.Persistence;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlanning;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay> Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

public sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    private const string RepeatedCall = "A call may appear only once.";

    public SaveDayPlanValidator(IHarbourDbContext db)
    {
        RuleFor(command => command.Stays).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(stays => stays.All(stay => stay is not null))
            .Must(stays => stays.Select(stay => stay.CallId).Distinct().Count() == stays.Count)
            .WithMessage(RepeatedCall)
            .DependentRules(() => RuleForEach(command => command.Stays)
                .ChildRules(stay => stay.RuleFor(s => s.Berth).KnownBerth(db)));
    }
}

public sealed class SaveDayPlanHandler(
    IHarbourDbContext db,
    IValidator<SaveDayPlanCommand> validator,
    HarbourLoader harbour,
    IVisitPlanner planner,
    CallRecorder recorder)
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Failures.Invalid(validation);
        }

        await using var transaction = await db.BeginPlanChangeAsync(cancellationToken);
        var ids = command.Stays.Select(stay => stay.CallId).ToList();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId)).ToDictionaryAsync(c => c.PublicId, cancellationToken);
        if (calls.Count != ids.Count)
        {
            return Failures.CallNotFound;
        }

        if (!command.Stays.All(stay => calls[stay.CallId].AcceptsChange(stay.ExpectedRevision)))
        {
            return Failures.CallChanged;
        }

        var broken = await BrokenRulesAsync(command.Stays, calls, cancellationToken);
        if (broken.Count > 0)
        {
            return Failures.Rules(broken);
        }

        foreach (var stay in command.Stays)
        {
            recorder.Plan(calls[stay.CallId], stay.Berth, stay.Arrival.ToUniversalTime());
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success(new SaveDayPlanResponse([.. ids.Select(id => CallResponse.From(calls[id]))]));
    }

    // The rules are checked on the harbour as it will be, so that planned calls may trade places.
    private async Task<IReadOnlyList<string>> BrokenRulesAsync(
        IReadOnlyList<DayPlanStay> stays, Dictionary<Guid, ShipCall> calls, CancellationToken cancellationToken)
    {
        var sent = stays
            .Select(stay => new PlannedStay(stay.CallId, stay.Berth, stay.Arrival.ToUniversalTime(), calls[stay.CallId].Stay))
            .ToList();
        var state = await harbour.LoadAsync(
            sent.Min(stay => stay.Arrival),
            sent.Max(stay => Instants.Add(stay.Arrival, stay.Stay)),
            calls.Keys,
            cancellationToken);
        state = state with { PlannedStays = [.. state.PlannedStays, .. sent] };

        return
        [
            .. sent
                .SelectMany(stay => planner.Check(state, calls[stay.CallId].ToVisit(), stay.BerthCode, stay.Arrival))
                .Distinct(),
        ];
    }
}
