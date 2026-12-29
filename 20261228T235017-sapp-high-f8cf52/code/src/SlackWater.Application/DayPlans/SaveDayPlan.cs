using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Application.Data;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay> Stays);

public sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator(IHarbourDb db)
    {
        RuleFor(command => command.Stays)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(stays => stays.All(stay => stay is not null))
            .WithMessage(Messages.MissingStay)
            .Must(stays => stays.DistinctBy(stay => stay.CallId).Count() == stays.Count)
            .WithMessage(Messages.DuplicateCall)
            .MustAsync((stays, cancellationToken) =>
                db.AreKnownBerthsAsync(stays.Select(stay => stay.Berth), cancellationToken))
            .WithMessage(Messages.UnknownBerth);
    }
}

public sealed class SaveDayPlanHandler(PlanSaver saver, IValidator<SaveDayPlanCommand> validator)
{
    public async Task<Result<SaveDayPlanResponse>> HandleAsync(
        SaveDayPlanCommand command, CancellationToken cancellationToken)
    {
        if (await validator.FailureAsync(command, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        return await saver.SaveAsync(command.Stays, cancellationToken);
    }
}
