using FluentValidation;

namespace SlackWater.Application.Common;

internal static class TextRules
{
    /// <summary>PostgreSQL refuses the NUL character in text.</summary>
    public static IRuleBuilderOptions<T, string> StorableText<T>(this IRuleBuilder<T, string> rule, int longest) =>
        rule.NotEmpty()
            .MaximumLength(longest)
            .Must(text => text?.Contains('\0', StringComparison.Ordinal) != true)
            .WithMessage(ErrorTexts.UnstorableText);
}
