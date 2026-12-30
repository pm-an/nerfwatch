using FluentValidation;

namespace SlackWater.Application.Common;

internal static class ValidationRules
{
    /// <summary>A text with 1 to a number of characters that PostgreSQL can store.</summary>
    public static IRuleBuilderOptions<T, string> StorableText<T>(this IRuleBuilder<T, string> rule, int maximumLength) =>
        rule.NotEmpty()
            .MaximumLength(maximumLength)
            .Must(text => !text.Contains('\0', StringComparison.Ordinal))
            .WithMessage(ErrorTexts.NoZeroCharacter);
}
