using FluentValidation;

namespace SlackWater.Application.Common;

internal static class InputRules
{
    /// <summary>Text with something in it that PostgreSQL can store: its text type has no NUL character.</summary>
    public static IRuleBuilderOptions<T, string> StorableText<T>(this IRuleBuilder<T, string> rule, int maximumLength) =>
        rule.NotEmpty().MaximumLength(maximumLength).Must(text => !text.Contains('\0')).WithMessage(ErrorTexts.UnstorableText);
}
