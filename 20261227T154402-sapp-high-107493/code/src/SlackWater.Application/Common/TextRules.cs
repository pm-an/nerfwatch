using System.Text;
using FluentValidation;

namespace SlackWater.Application.Common;

internal static class TextRules
{
    public static IRuleBuilderOptions<T, string> Storable<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(IsStorable).WithMessage(ErrorTexts.UnstorableText);

    /// <summary>The database takes neither the null character nor half a surrogate pair.</summary>
    private static bool IsStorable(string text)
    {
        for (var index = 0; index < text.Length; index++)
        {
            if (text[index] == '\0' || !Rune.TryGetRuneAt(text, index, out var rune))
            {
                return false;
            }

            index += rune.Utf16SequenceLength - 1;
        }

        return true;
    }
}
