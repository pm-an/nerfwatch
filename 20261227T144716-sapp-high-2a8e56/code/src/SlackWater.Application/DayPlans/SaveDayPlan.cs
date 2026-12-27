using FluentValidation;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay> Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

public sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator()
    {
        RuleFor(command => command.Stays)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(stays => stays.All(stay => stay is not null)).WithMessage(ValidationMessages.MissingStay)
            .Must(stays => stays.DistinctBy(stay => stay.CallId).Count() == stays.Count).WithMessage(ValidationMessages.SameCallTwice);
    }
}

public sealed class SaveDayPlanHandler(StaySaver saver, IValidator<SaveDayPlanCommand> validator)
{
    public async Task<Outcome<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand command, CancellationToken cancellationToken)
    {
        if (await validator.FindErrorsAsync(command, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        WantedStay[] wanted =
            [.. command.Stays.Select(stay => new WantedStay(stay.CallId, new Slot(stay.Berth, stay.Arrival), stay.ExpectedRevision))];
        var saved = await saver.SaveAsync(wanted, cancellationToken);
        return saved.Map(calls => new SaveDayPlanResponse(calls));
    }
}
