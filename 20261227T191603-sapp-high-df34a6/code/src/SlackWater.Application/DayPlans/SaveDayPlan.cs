using FluentValidation;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Harbours;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay> Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

public sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleFor(command => command.Stays).NotEmpty();
        RuleForEach(command => command.Stays).NotNull();
        RuleFor(command => command.Stays)
            .Must(stays => stays.DistinctBy(stay => stay.CallId).Count() == stays.Count)
            .WithMessage(ErrorTexts.SameCallTwice);
    }
}

public sealed class SaveDayPlanHandler(StaySaver saver, IValidator<SaveDayPlanCommand> validator)
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand command, CancellationToken cancellationToken)
    {
        if (validator.FindProblems(command) is { } problems)
        {
            return problems;
        }

        var saved = await saver.SaveAsync(command.Stays, cancellationToken);
        return saved.Match<Result<SaveDayPlanResponse>>(
            calls => new SaveDayPlanResponse([.. calls.Select(CallResponse.From)]),
            failure => failure);
    }
}
