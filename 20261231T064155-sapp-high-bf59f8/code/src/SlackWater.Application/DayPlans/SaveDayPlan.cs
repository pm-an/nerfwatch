using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Application.Results;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanStay(Guid? CallId, string? Berth, DateTimeOffset? Arrival, int? ExpectedRevision);

public sealed record SaveDayPlanCommand(IReadOnlyList<SaveDayPlanStay?>? Stays);

public sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator(IHarbourDb db)
    {
        RuleFor(command => command.Stays).NotEmpty();
        RuleForEach(command => command.Stays).NotNull().ChildRules(stay =>
        {
            stay.RuleFor(item => item!.CallId).NotNull();
            stay.RuleFor(item => item!.Berth).NotNull();
            stay.RuleFor(item => item!.Arrival).NotNull();
            stay.RuleFor(item => item!.ExpectedRevision).NotNull();
        });
        RuleFor(command => command.Stays)
            .Must(stays => stays!.OfType<SaveDayPlanStay>().GroupBy(stay => stay.CallId).All(group => group.Count() == 1))
            .WithMessage(ErrorTexts.CallTwice)
            .MustAsync(async (stays, cancellationToken) =>
            {
                var known = await db.BerthCodesAsync(cancellationToken);
                return stays!.All(stay => stay?.Berth is null || known.Contains(stay.Berth));
            })
            .WithMessage(ErrorTexts.UnknownBerth)
            .When(command => command.Stays is not null);
    }
}

public sealed class SaveDayPlanHandler(
    IValidator<SaveDayPlanCommand> validator, IHarbourDb db, HarbourReader harbour, IVisitPlanner planner, CallHistory history)
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand command, CancellationToken cancellationToken)
    {
        if (await validator.FailureAsync(command, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        SaveDayPlanStay[] sent = [.. command.Stays!.OfType<SaveDayPlanStay>()];
        await using var change = await db.BeginHarbourChangeAsync(cancellationToken);
        var ids = sent.Select(stay => stay.CallId!.Value).ToArray();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId))
            .ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count < sent.Length)
        {
            return Failure.NotFound();
        }

        if (Refusal(sent, calls) is { } refusal)
        {
            return refusal;
        }

        var violations = await ViolationsAsync(sent, calls, cancellationToken);
        if (violations.Count > 0)
        {
            return Failure.Broken(violations);
        }

        foreach (var stay in sent)
        {
            history.RecordPlanned(calls[stay.CallId!.Value], stay.Berth!, stay.Arrival!.Value);
        }

        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return new SaveDayPlanResponse([.. sent.Select(stay => CallResponse.From(calls[stay.CallId!.Value]))]);
    }

    private static Failure? Refusal(SaveDayPlanStay[] sent, Dictionary<Guid, ShipCall> calls) => sent
        .Select(stay => calls[stay.CallId!.Value].RefusalOfChange(stay.ExpectedRevision!.Value))
        .FirstOrDefault(refusal => refusal is not null);

    /// <summary>Checks every sent stay against the harbour as it will be with all of them in place.</summary>
    private async Task<IReadOnlyList<string>> ViolationsAsync(
        SaveDayPlanStay[] sent, Dictionary<Guid, ShipCall> calls, CancellationToken cancellationToken)
    {
        PlannedStay[] added =
        [
            .. sent.Select(stay => new PlannedStay(
                stay.CallId!.Value, stay.Berth!, stay.Arrival!.Value, calls[stay.CallId!.Value].Stay)),
        ];
        var state = await harbour.ReadAsync(
            added.Min(stay => stay.Arrival),
            added.Max(stay => HarbourTimes.Shift(stay.Arrival, stay.Stay)),
            cancellationToken);
        var after = state with
        {
            PlannedStays = [.. state.PlannedStays.Where(stay => !calls.ContainsKey(stay.CallId)), .. added],
        };

        return
        [
            .. added
                .SelectMany(stay => planner.Check(after, calls[stay.CallId].ToVisit(), stay.BerthCode, stay.Arrival))
                .Distinct(),
        ];
    }
}
