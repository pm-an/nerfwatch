using FluentValidation;
using SlackWater.Application.Validation;

namespace SlackWater.Application.Calls;

internal sealed class CreateCallValidator : AbstractValidator<CreateCallCommand>
{
    public CreateCallValidator()
    {
        RuleFor(command => command.VesselName).IsText(100);
        RuleFor(command => command.Length).GreaterThan(0).WithMessage(ErrorTexts.NotAboveZero);
        RuleFor(command => command.Draught).GreaterThan(0).WithMessage(ErrorTexts.NotAboveZero);
        RuleFor(command => command.StayMinutes).InclusiveBetween(30, 20160);
        RuleFor(command => command.Priority).InclusiveBetween(1, 5);
    }
}
