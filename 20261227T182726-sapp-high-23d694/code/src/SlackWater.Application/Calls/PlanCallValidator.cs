using FluentValidation;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Validation;

namespace SlackWater.Application.Calls;

internal sealed class PlanCallValidator : AbstractValidator<PlanCallCommand>
{
    public PlanCallValidator(IHarbourDb db) =>
        RuleFor(command => command.Berth)
            .MustAsync((berth, cancellationToken) => db.HasBerthsAsync([berth], cancellationToken))
            .WithMessage(ErrorTexts.UnknownBerth);
}
