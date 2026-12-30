using FluentValidation;

namespace SlackWater.Application.Common;

internal static class TextRules
{
    /// <summary>A text of 1 to <paramref name="longest"/> characters that the database can hold.</summary>
    public static IRuleBuilderOptions<T, string> Text<T>(this IRuleBuilder<T, string> rule, int longest) =>
        rule.Length(1, longest)
            .Must(text => !text.Contains('\0', StringComparison.Ordinal))
            .WithMessage(ErrorTexts.NullCharacter);
}
