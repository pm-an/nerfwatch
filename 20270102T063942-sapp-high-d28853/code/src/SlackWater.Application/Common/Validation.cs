using System.Text;
using FluentValidation;

namespace SlackWater.Application.Common;

internal static class Validation
{
    public static async Task<Failure?> FailureForAsync<T>(this IValidator<T> validator, T input, CancellationToken cancellationToken)
    {
        var outcome = await validator.ValidateAsync(input, cancellationToken);
        return outcome.IsValid ? null : Failure.Invalid(string.Join(' ', outcome.Errors.Select(error => error.ErrorMessage)));
    }

    /// <summary>Text the database accepts: well-formed and without the null character.</summary>
    public static IRuleBuilderOptions<T, string> Storable<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(text => text is null || IsStorable(text)).WithMessage(ErrorTexts.Unstorable);

    private static bool IsStorable(string text)
    {
        for (var rest = text.AsSpan(); !rest.IsEmpty;)
        {
            if (Rune.DecodeFromUtf16(rest, out var rune, out var length) != System.Buffers.OperationStatus.Done || rune.Value == 0)
            {
                return false;
            }

            rest = rest[length..];
        }

        return true;
    }
}
