using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanStay(Guid? CallId, string? Berth, DateTimeOffset? Arrival, int? ExpectedRevision);

public sealed record SaveDayPlanCommand(IReadOnlyList<SaveDayPlanStay?>? Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

public sealed class SaveDayPlanStayValidator : AbstractValidator<SaveDayPlanStay?>
{
    public SaveDayPlanStayValidator()
    {
        RuleFor(stay => stay!.CallId).NotNull();
        RuleFor(stay => stay!.Berth).NotEmpty();
        RuleFor(stay => stay!.Arrival).NotNull();
        RuleFor(stay => stay!.ExpectedRevision).NotNull();
    }
}

public sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator()
    {
        RuleFor(command => command.Stays)
            .NotEmpty()
            .Must(stays => stays!.Where(stay => stay?.CallId is not null).GroupBy(stay => stay!.CallId).All(group => group.Count() == 1))
            .When(command => command.Stays is not null, ApplyConditionTo.CurrentValidator)
            .WithMessage(ErrorTexts.CallTwice);
        RuleForEach(command => command.Stays).NotNull().SetValidator(new SaveDayPlanStayValidator());
    }
}

public sealed class SaveDayPlanHandler(
    ISlackWaterDb db, HarbourReader reader, CallJournal journal, IVisitPlanner planner, IValidator<SaveDayPlanCommand> validator)
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand command, CancellationToken cancellationToken)
    {
        if (validator.Failure(command) is { } invalid)
        {
            return invalid;
        }

        DayPlanStay[] stays = [.. command.Stays!.Select(stay =>
            new DayPlanStay(stay!.CallId!.Value, stay.Berth!, stay.Arrival!.Value, stay.ExpectedRevision!.Value))];

        await using var write = await db.BeginWriteAsync(cancellationToken);
        var berths = await reader.BerthsAsync(cancellationToken);
        if (stays.Any(stay => berths.All(berth => berth.Code != stay.Berth)))
        {
            return Failure.Invalid(nameof(command.Stays), ErrorTexts.UnknownBerth);
        }

        var ids = stays.Select(stay => stay.CallId).ToArray();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId)).ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count < stays.Length)
        {
            return Failure.NotFound();
        }

        if (stays.Any(stay => !calls[stay.CallId].AcceptsChangeFrom(stay.ExpectedRevision)))
        {
            return Failure.Conflict();
        }

        var violations = await ViolationsAsync(stays, calls, cancellationToken);
        if (violations.Count > 0)
        {
            return Failure.BrokenRules(violations);
        }

        return await SaveAsync(stays, calls, write.CommitAsync, cancellationToken);
    }

    /// <summary>Checks every sent stay on the harbour as it will be with all of them in place.</summary>
    private async Task<List<string>> ViolationsAsync(
        DayPlanStay[] stays, Dictionary<Guid, ShipCall> calls, CancellationToken cancellationToken)
    {
        var from = stays.Min(stay => stay.Arrival);
        var to = stays.Max(stay => stay.Arrival.Shift(calls[stay.CallId].ToVisit().Stay));
        var state = await reader.StateAsync(from, to, cancellationToken);
        var future = state with
        {
            PlannedStays =
            [
                .. state.PlannedStays.Where(planned => !calls.ContainsKey(planned.CallId)),
                .. stays.Select(stay => HarbourReader.Stay(stay.CallId, stay.Berth, stay.Arrival, calls[stay.CallId].StayMinutes)),
            ],
        };

        return [.. stays
            .SelectMany(stay => planner.Check(future, calls[stay.CallId].ToVisit(), stay.Berth, stay.Arrival))
            .Distinct()];
    }

    private async Task<SaveDayPlanResponse> SaveAsync(
        DayPlanStay[] stays,
        Dictionary<Guid, ShipCall> calls,
        Func<CancellationToken, Task> commit,
        CancellationToken cancellationToken)
    {
        foreach (var stay in stays)
        {
            var call = calls[stay.CallId];
            var kind = call.PlanAt(stay.Berth, stay.Arrival);
            journal.Record(call, kind, CallJournal.Planned(stay.Berth, stay.Arrival));
        }

        await db.SaveChangesAsync(cancellationToken);
        await commit(cancellationToken);
        return new SaveDayPlanResponse([.. stays.Select(stay => CallResponse.From(calls[stay.CallId]))]);
    }
}
