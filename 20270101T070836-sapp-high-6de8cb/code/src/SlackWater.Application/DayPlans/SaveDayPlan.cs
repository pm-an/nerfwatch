using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanStay(Guid? CallId, string? Berth, DateTimeOffset? Arrival, int? ExpectedRevision);

public sealed record SaveDayPlanCommand(IReadOnlyList<SaveDayPlanStay?>? Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

internal sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator()
    {
        RuleFor(command => command.Stays)
            .NotEmpty()
            .Must(stays => stays is null || IsEachCallOnce(stays))
            .WithMessage(ErrorTexts.RepeatedCall);
        RuleForEach(command => command.Stays).NotNull().SetValidator(new StayValidator()!);
    }

    private static bool IsEachCallOnce(IReadOnlyList<SaveDayPlanStay?> stays)
    {
        var ids = stays.Select(stay => stay?.CallId).OfType<Guid>().ToList();
        return ids.Count == ids.Distinct().Count();
    }

    private sealed class StayValidator : AbstractValidator<SaveDayPlanStay>
    {
        public StayValidator()
        {
            RuleFor(stay => stay.CallId).NotNull();
            RuleFor(stay => stay.Berth).NotNull();
            RuleFor(stay => stay.Arrival).SupportedTime();
            RuleFor(stay => stay.ExpectedRevision).NotNull();
        }
    }
}

public sealed class SaveDayPlanHandler(
    IHarbourDb db, IVisitPlanner planner, IValidator<SaveDayPlanCommand> validator, TimeProvider clock)
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(
        SaveDayPlanCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToFailure();
        }

        var stays = command.Stays!
            .Select(stay => new DayPlanStay(
                stay!.CallId!.Value, stay.Berth!, stay.Arrival!.Value.ToStored(), stay.ExpectedRevision!.Value))
            .ToList();
        await using var transaction = await db.BeginPlanningAsync(cancellationToken);
        var codes = await db.BerthCodesAsync(cancellationToken);
        if (stays.Any(stay => !codes.Contains(stay.Berth)))
        {
            return InvalidInput.For(nameof(command.Stays), ErrorTexts.UnknownBerth);
        }

        var ids = stays.Select(stay => stay.CallId).ToList();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId))
            .ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count < stays.Count)
        {
            return new Missing(ErrorTexts.UnknownCall);
        }

        if (stays.Any(stay => !calls[stay.CallId].AcceptsChangeTo(stay.ExpectedRevision)))
        {
            return new Conflict(ErrorTexts.StaleCall);
        }

        var violations = await ViolationsAsync(stays, calls, cancellationToken);
        if (violations.Count > 0)
        {
            return new RulesBroken(violations);
        }

        Save(stays, calls);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new SaveDayPlanResponse([.. stays.Select(stay => CallResponse.From(calls[stay.CallId]))]);
    }

    /// <summary>Every broken rule of all stays, judged on the harbour as it will be with all of them in place.</summary>
    private async Task<IReadOnlyList<string>> ViolationsAsync(
        List<DayPlanStay> stays, Dictionary<Guid, ShipCall> calls, CancellationToken cancellationToken)
    {
        var period = new Interval(
            stays.Min(stay => stay.Arrival), stays.Max(stay => stay.Arrival + calls[stay.CallId].Stay));
        var state = await db.StateAsync(period, cancellationToken);
        var sent = stays.Select(
            stay => new PlannedStay(stay.CallId, stay.Berth, stay.Arrival, calls[stay.CallId].Stay));
        var after = state with
        {
            PlannedStays = [.. state.PlannedStays.Where(planned => !calls.ContainsKey(planned.CallId)), .. sent],
        };
        return
        [
            .. stays
                .SelectMany(stay => planner.Check(after, calls[stay.CallId].ToVisit(), stay.Berth, stay.Arrival))
                .Distinct(),
        ];
    }

    private void Save(List<DayPlanStay> stays, Dictionary<Guid, ShipCall> calls)
    {
        var now = clock.GetUtcNow();
        foreach (var stay in stays)
        {
            var call = calls[stay.CallId];
            db.RecordPlanned(call, call.Plan(stay.Berth, stay.Arrival), now);
        }
    }
}
