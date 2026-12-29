using FluentValidation;

namespace SlackWater.Application.Common;

internal static class ValidationRules
{
    private const char NullCharacter = '\0';

    /// <summary>Text of at least one visible character that the database can store.</summary>
    public static IRuleBuilderOptions<T, string> StorableText<T>(this IRuleBuilder<T, string> rule, int longest) =>
        rule.NotEmpty()
            .MaximumLength(longest)
            .Must(text => text?.Contains(NullCharacter, StringComparison.Ordinal) != true)
            .WithMessage(ErrorTexts.NullCharacter);
}
