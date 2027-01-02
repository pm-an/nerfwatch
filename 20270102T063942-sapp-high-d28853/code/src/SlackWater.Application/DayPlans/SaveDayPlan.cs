using FluentValidation;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay> Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

public sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator()
    {
        RuleFor(command => command.Stays).NotEmpty();
        RuleForEach(command => command.Stays).NotNull().ChildRules(stay =>
            stay.RuleFor(item => item.Berth).NotEmpty().Storable());
        RuleFor(command => command.Stays)
            .Must(stays => stays.OfType<DayPlanStay>().GroupBy(stay => stay.CallId).All(group => group.Count() == 1))
            .WithMessage(ErrorTexts.RepeatedCall)
            .When(command => command.Stays is not null);
    }
}

public sealed class SaveDayPlanHandler(Planning planning, IValidator<SaveDayPlanCommand> validator)
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (await validator.FailureForAsync(command, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var saved = await planning.SaveAsync(command.Stays, cancellationToken);
        return saved.Match<Result<SaveDayPlanResponse>>(calls => new SaveDayPlanResponse(calls), failure => failure);
    }
}
