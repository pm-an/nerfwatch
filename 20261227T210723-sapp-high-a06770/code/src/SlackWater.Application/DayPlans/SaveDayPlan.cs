using FluentValidation;
using SlackWater.Application.Calls;
using SlackWater.Application.Results;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay> Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

public sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator()
    {
        RuleFor(command => command.Stays).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(Messages.StaysRequired)
            .Must(stays => stays.All(stay => stay is { Berth: not null })).WithMessage(Messages.InvalidInput)
            .Must(stays => stays.DistinctBy(stay => stay.CallId).Count() == stays.Count).WithMessage(Messages.CallTwice);
    }
}

public sealed class SaveDayPlanHandler(IValidator<SaveDayPlanCommand> validator, StaySaver saver)
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (await validator.CheckAsync(command, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var saved = await saver.SaveAsync(command.Stays, cancellationToken);
        return saved.Match<Result<SaveDayPlanResponse>>(calls => new SaveDayPlanResponse(calls), failure => failure);
    }
}
