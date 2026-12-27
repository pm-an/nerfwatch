using FluentValidation;

namespace SlackWater.Application.Common;

internal static class TextRules
{
    /// <summary>Text the database can hold: it counts code points, as the column does, and has no null character.</summary>
    public static IRuleBuilderOptions<T, string> StorableText<T>(this IRuleBuilder<T, string> rule, int maximum) =>
        rule.NotEmpty()
            .Must(text => text.EnumerateRunes().Count() <= maximum).WithMessage(InputTexts.TooLong(maximum))
            .Must(text => !text.Contains('\0', StringComparison.Ordinal)).WithMessage(InputTexts.NullCharacter);
}
