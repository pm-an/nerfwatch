using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Application.Data;

namespace SlackWater.Application.Calls.PlanCall;

internal sealed class PlanCallValidator : AbstractValidator<PlanCallCommand>
{
    public PlanCallValidator(IHarbourDb db) =>
        RuleFor(command => command.Berth)
            .MustAsync((code, cancellationToken) => db.HasBerthsAsync([code], cancellationToken))
            .WithMessage(ErrorTexts.UnknownBerth);
}
