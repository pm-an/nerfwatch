using FluentValidation;

namespace SlackWater.Application.Common;

internal static class TextRules
{
    /// <summary>The database cannot store the null character in a text.</summary>
    public static IRuleBuilderOptions<T, string> IsPlainText<T>(this IRuleBuilder<T, string> rule, int maximumLength) =>
        rule.NotEmpty().MaximumLength(maximumLength).Must(text => !text.Contains('\0')).WithMessage(ErrorTexts.NoNullCharacter);
}
