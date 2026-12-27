using FluentValidation;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Validation;

namespace SlackWater.Application.DayPlans;

internal sealed class SaveDayPlanValidator : AbstractValidator<SaveDayPlanCommand>
{
    public SaveDayPlanValidator(IHarbourDb db) =>
        RuleFor(command => command.Stays)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ErrorTexts.NoStays)
            .Must(stays => stays.All(stay => stay is not null)).WithMessage(ErrorTexts.EmptyStay)
            .Must(stays => stays.DistinctBy(stay => stay.CallId).Count() == stays.Count).WithMessage(ErrorTexts.RepeatedCall)
            .MustAsync((stays, cancellationToken) => db.HasBerthsAsync(stays.Select(stay => stay.Berth), cancellationToken))
            .WithMessage(ErrorTexts.UnknownBerth);
}
