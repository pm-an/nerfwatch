using FluentValidation;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay> Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

public sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator(IHarbourDb db) =>
        RuleFor(command => command.Stays)
            .Cascade(CascadeMode.Stop)
            .Must(stays => stays.Count > 0 && stays.All(stay => stay is not null))
            .WithMessage(ErrorTexts.NoStays)
            .Must(stays => stays.DistinctBy(stay => stay.CallId).Count() == stays.Count)
            .WithMessage(ErrorTexts.SameCallTwice)
            .MustAsync(async (stays, cancellationToken) =>
                (await db.ReadBerthCodesAsync(cancellationToken)).IsSupersetOf(stays.Select(stay => stay.Berth)))
            .WithMessage(ErrorTexts.UnknownBerth);
}

public sealed class SaveDayPlanHandler(StayWriter stays, IValidator<SaveDayPlanCommand> validator)
    : ValidatedHandler<SaveDayPlanCommand, SaveDayPlanResponse>(validator)
{
    protected override async Task<Result<SaveDayPlanResponse>> ExecuteAsync(SaveDayPlanCommand request, CancellationToken cancellationToken)
    {
        NewStay[] newStays = [.. request.Stays.Select(stay => new NewStay(stay.CallId, stay.Berth, stay.Arrival, stay.ExpectedRevision))];
        var saved = await stays.SaveAsync(newStays, cancellationToken);
        return saved.Map(calls => new SaveDayPlanResponse(calls));
    }
}
