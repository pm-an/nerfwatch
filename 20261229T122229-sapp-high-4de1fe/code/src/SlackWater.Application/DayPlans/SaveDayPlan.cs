using FluentValidation;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay?>? Stays);

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);

internal sealed class DayPlanStayValidator : AbstractValidator<DayPlanStay>
{
    public DayPlanStayValidator()
    {
        RuleFor(stay => stay.CallId).NotNull();
        RuleFor(stay => stay.Berth).Text(100);
        RuleFor(stay => stay.Arrival).NotNull();
        RuleFor(stay => stay.ExpectedRevision).NotNull();
    }
}

internal sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator()
    {
        RuleFor(command => command.Stays)
            .NotEmpty()
            .Must(stays => stays is null || stays.Select(stay => stay?.CallId).Distinct().Count() == stays.Count)
            .WithMessage(Messages.DuplicateCall);
        RuleForEach(command => command.Stays).NotNull().SetValidator(new DayPlanStayValidator()!);
    }
}

public sealed class SaveDayPlanHandler(IValidator<SaveDayPlanCommand> validator, PlanWriter writer)
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(SaveDayPlanCommand command, CancellationToken cancellationToken)
    {
        if (await validator.FailureOfAsync(command, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var stays = command.Stays!
            .Select(stay => new RequestedStay(stay!.CallId!.Value, stay.Berth!, stay.Arrival!.Value, stay.ExpectedRevision!.Value))
            .ToList();
        var saved = await writer.SaveAsync(stays, cancellationToken);

        return saved.Match<Result<SaveDayPlanResponse>>(calls => new SaveDayPlanResponse(calls), failure => failure);
    }
}
