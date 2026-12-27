using System.Buffers;
using System.Text;
using FluentValidation;

namespace SlackWater.Application.Common;

internal static class TextRules
{
    private const string Unstorable = "'{PropertyName}' holds characters that cannot be stored.";

    public static IRuleBuilderOptions<T, string> BoundedText<T>(this IRuleBuilder<T, string> rule, int longest) =>
        rule.Length(1, longest).Must(IsStorable).WithMessage(Unstorable);

    // PostgreSQL takes neither a null character nor half of a surrogate pair.
    private static bool IsStorable(string text)
    {
        for (var index = 0; index < text.Length;)
        {
            if (text[index] == '\0' || Rune.DecodeFromUtf16(text.AsSpan(index), out _, out var used) != OperationStatus.Done)
            {
                return false;
            }

            index += used;
        }

        return true;
    }
}
