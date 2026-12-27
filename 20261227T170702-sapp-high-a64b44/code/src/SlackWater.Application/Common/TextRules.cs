using FluentValidation;

namespace SlackWater.Application.Common;

internal static class TextRules
{
    private const char Nul = '\0';

    /// <summary>Text with 1 to a number of characters, counted as a reader does and as the database does: an emoji is one.</summary>
    public static IRuleBuilderOptions<T, string> MustBeText<T>(this IRuleBuilder<T, string> rule, int maxLength) =>
        rule
            .Must(text => text.Length > 0 && text.EnumerateRunes().Count() <= maxLength)
            .WithMessage(ErrorTexts.TextLength(maxLength))
            .Must(text => !text.Contains(Nul, StringComparison.Ordinal))
            .WithMessage(ErrorTexts.TextUnreadable);
}
