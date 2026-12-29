using FluentValidation;

namespace SlackWater.Application.Common;

internal static class InputRules
{
    /// <summary>PostgreSQL cannot store the NUL character that JSON allows in a text.</summary>
    public static IRuleBuilderOptions<T, string> IsText<T>(this IRuleBuilder<T, string> rule, int maximumLength) =>
        rule.NotEmpty().MaximumLength(maximumLength).Must(text => !text.Contains('\0')).WithMessage(InputErrors.NoNulCharacter);
}
