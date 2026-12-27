using FluentValidation;

namespace SlackWater.Application.Validation;

internal static class TextRules
{
    /// <summary>Visible text of at most <paramref name="longest"/> characters that the database can hold.</summary>
    public static IRuleBuilderOptions<T, string> IsText<T>(this IRuleBuilder<T, string> rule, int longest) =>
        rule.NotEmpty()
            .Must(text => text.EnumerateRunes().Count() <= longest).WithMessage(ErrorTexts.TooLong)
            .Must(text => !text.Contains('\0', StringComparison.Ordinal)).WithMessage(ErrorTexts.UnreadableCharacter);
}
