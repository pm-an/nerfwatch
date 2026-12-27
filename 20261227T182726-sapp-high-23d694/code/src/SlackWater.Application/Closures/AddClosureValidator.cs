using FluentValidation;
using SlackWater.Application.Validation;

namespace SlackWater.Application.Closures;

internal sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    public AddClosureValidator()
    {
        RuleFor(command => command.To).GreaterThan(command => command.From).WithMessage(ErrorTexts.EndNotAfterStart);
        RuleFor(command => command.Reason).IsText(200);
    }
}
