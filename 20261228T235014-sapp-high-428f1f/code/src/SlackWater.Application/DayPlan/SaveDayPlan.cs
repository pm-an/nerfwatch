using FluentValidation;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;

namespace SlackWater.Application.DayPlan;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay> Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

public sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator()
    {
        RuleFor(command => command.Stays).NotEmpty();
        RuleForEach(command => command.Stays).NotNull();
        RuleFor(command => command.Stays)
            .Must(stays => stays.DistinctBy(stay => stay.CallId).Count() == stays.Count)
            .When(command => command.Stays.All(stay => stay is not null))
            .WithMessage(ErrorTexts.RepeatedCall);
    }
}

public sealed class SaveDayPlanHandler(StaySaver stays) : IHandler<SaveDayPlanCommand, SaveDayPlanResponse>
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand command, CancellationToken cancellationToken)
    {
        var saved = await stays.SaveAsync(command.Stays, cancellationToken);
        return saved.Match<Result<SaveDayPlanResponse>>(calls => new SaveDayPlanResponse(calls), failure => failure);
    }
}
