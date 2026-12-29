using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay> Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

internal sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator()
    {
        RuleFor(plan => plan.Stays).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .ForEach(stay => stay.NotNull())
            .Must(stays => stays.GroupBy(stay => stay.CallId).All(call => call.Count() == 1)).WithMessage(InputErrors.CallTwice);
    }
}

internal sealed class SaveDayPlanHandler(IHarbourDb db, IVisitPlanner planner, TimeProvider clock)
    : IHandler<SaveDayPlanCommand, SaveDayPlanResponse>
{
    public Task<Result<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand request, CancellationToken cancellationToken) =>
        db.InTurnAsync(turn => SaveAsync(request.Stays, turn), cancellationToken);

    private async Task<Result<SaveDayPlanResponse>> SaveAsync(IReadOnlyList<DayPlanStay> stays, CancellationToken cancellationToken)
    {
        var state = await db.ReadStateAsync(cancellationToken);
        if (stays.ExceptBy(state.Berths.Select(berth => berth.Code), stay => stay.Berth).Any())
        {
            return new Failure.InvalidInput(nameof(DayPlanStay.Berth), InputErrors.UnknownBerth);
        }

        var ids = stays.Select(stay => stay.CallId).ToList();
        var calls = await db.Calls.Where(call => ids.Contains(call.PublicId)).ToDictionaryAsync(call => call.PublicId, cancellationToken);
        if (calls.Count < stays.Count)
        {
            return new Failure.UnknownCall();
        }

        if (stays.Any(stay => !calls[stay.CallId].CanChange(stay.ExpectedRevision)))
        {
            return new Failure.ChangedCall();
        }

        var violations = FindViolations(state, stays, calls);
        if (violations.Count > 0)
        {
            return new Failure.BrokenRules(violations);
        }

        var now = clock.GetUtcNow();
        foreach (var stay in stays)
        {
            db.Record(calls[stay.CallId].Plan(new Slot(stay.Berth, stay.Arrival), now));
        }

        await db.SaveChangesAsync(cancellationToken);
        return new SaveDayPlanResponse([.. stays.Select(stay => CallResponse.Of(calls[stay.CallId]))]);
    }

    /// <summary>Checks every stay in the harbour as it will be, so that two planned calls can swap places.</summary>
    private List<string> FindViolations(HarbourState state, IReadOnlyList<DayPlanStay> stays, Dictionary<Guid, ShipCall> calls)
    {
        var planned = state with
        {
            PlannedStays =
            [
                .. state.PlannedStays.Where(stay => !calls.ContainsKey(stay.CallId)),
                .. stays.Select(stay => new PlannedStay(stay.CallId, stay.Berth, stay.Arrival, calls[stay.CallId].Stay)),
            ],
        };
        return [.. stays
            .SelectMany(stay => planner.Check(planned, calls[stay.CallId].ToVisit(), stay.Berth, stay.Arrival))
            .Distinct()];
    }
}
