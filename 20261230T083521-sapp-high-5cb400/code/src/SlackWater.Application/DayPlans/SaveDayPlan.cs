using FluentValidation;
using SlackWater.Application.Common;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay> Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

public sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator(ISlackWaterDb db)
    {
        RuleFor(command => command.Stays).Cascade(CascadeMode.Stop)
            .NotEmpty()
            // A JSON array may hold nulls, whatever the element type says.
            .Must(stays => stays.All(stay => stay is not null)).WithMessage(ErrorTexts.Invalid)
            .Must(stays => stays.DistinctBy(stay => stay.CallId).Count() == stays.Count).WithMessage(ErrorTexts.RepeatedCall)
            .MustAsync(async (stays, cancellationToken) =>
            {
                var codes = await db.BerthCodesAsync(cancellationToken);
                return stays.All(stay => codes.Contains(stay.Berth));
            })
            .WithMessage(ErrorTexts.UnknownBerth);
    }
}

public sealed class SaveDayPlanHandler(StayWriter writer, IValidator<SaveDayPlanCommand> validator)
    : ValidatingHandler<SaveDayPlanCommand, SaveDayPlanResponse>(validator)
{
    protected override async Task<Result<SaveDayPlanResponse>> ExecuteAsync(SaveDayPlanCommand command, CancellationToken cancellationToken)
    {
        var saved = await writer.SaveAsync(command.Stays, cancellationToken);
        return saved.Value is { } calls ? new SaveDayPlanResponse(calls) : saved.Failure!;
    }
}
