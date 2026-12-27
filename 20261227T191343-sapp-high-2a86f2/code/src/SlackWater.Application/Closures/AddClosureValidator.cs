using FluentValidation;
using SlackWater.Application.Common;

namespace SlackWater.Application.Closures;

internal sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    private const int MostReasonCharacters = 200;

    public AddClosureValidator()
    {
        RuleFor(command => command.To).GreaterThan(command => command.From).WithMessage(ErrorTexts.StartBeforeEnd);
        RuleFor(command => command.Reason).HasCharacters(MostReasonCharacters, ErrorTexts.ReasonLength);
    }
}
