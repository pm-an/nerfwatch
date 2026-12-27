using FluentValidation;

namespace SlackWater.Application.Common;

internal static class ValidationExtensions
{
    private const char NullCharacter = '\0';

    public static InvalidInput? FindProblems<T>(this IValidator<T> validator, T request)
    {
        var outcome = validator.Validate(request);
        return outcome.IsValid ? null : new InvalidInput(outcome.ToDictionary().AsReadOnly());
    }

    /// <summary>Text that is not blank and that the database can keep.</summary>
    public static IRuleBuilderOptions<T, string> IsText<T>(this IRuleBuilder<T, string> rule, int maximumLength) =>
        rule.NotEmpty()
            .MaximumLength(maximumLength)
            .Must(text => !text.Contains(NullCharacter)).WithMessage(ErrorTexts.UnstorableText);
}
