using FluentValidation;

namespace SlackWater.Application.Common;

internal static class Validation
{
    public static async Task<Failure?> FailureOfAsync<T>(this IValidator<T> validator, T input, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(input, cancellationToken);
        return result.IsValid ? null : new Failure(FailureKind.Invalid, Messages.InvalidInput, result.ToDictionary().AsReadOnly());
    }

    public static IRuleBuilderOptions<T, string?> Text<T>(this IRuleBuilder<T, string?> rule, int maxLength) =>
        rule.NotNull()
            .Length(1, maxLength)
            .Must(text => text is null || IsStorable(text)).WithMessage(Messages.UnstorableText);

    // The database holds neither the null character nor half of a surrogate pair.
    private static bool IsStorable(string text)
    {
        var runes = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            runes += rune.Utf16SequenceLength;
            if (rune.Value == 0 || (rune == System.Text.Rune.ReplacementChar && !text.Contains('\uFFFD', StringComparison.Ordinal)))
            {
                return false;
            }
        }

        return runes == text.Length;
    }
}
