using FluentValidation;

namespace SlackWater.Application.Common;

internal static class TextRules
{
    /// <summary>Counts characters as a reader does: one emoji is one character. PostgreSQL cannot store a null character.</summary>
    public static IRuleBuilderOptions<T, string> HasCharacters<T>(this IRuleBuilder<T, string> rule, int most, string lengthMessage) => rule
        .Must(text => text.Length > 0 && text.EnumerateRunes().Count() <= most).WithMessage(lengthMessage)
        .Must(text => !text.Contains('\0', StringComparison.Ordinal)).WithMessage(ErrorTexts.NullCharacter);
}
