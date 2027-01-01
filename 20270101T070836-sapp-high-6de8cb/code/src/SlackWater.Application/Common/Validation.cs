using FluentValidation;
using FluentValidation.Results;

namespace SlackWater.Application.Common;

internal static class Validation
{
    public static InvalidInput ToFailure(this ValidationResult result) =>
        new(result.ToDictionary().ToDictionary(entry => entry.Key, entry => entry.Value));

    public static IRuleBuilderOptions<T, DateTimeOffset?> SupportedTime<T>(this IRuleBuilder<T, DateTimeOffset?> rule) =>
        rule.NotNull()
            .Must(time => time is null || Times.IsSupported(time.Value))
            .WithMessage(ErrorTexts.UnsupportedTime);

    public static IRuleBuilderOptions<T, DateTimeOffset?> ViewableTime<T>(this IRuleBuilder<T, DateTimeOffset?> rule) =>
        rule.NotNull()
            .Must(time => time is null || Times.IsViewable(time.Value))
            .WithMessage(ErrorTexts.UnsupportedTime);

    public static IRuleBuilderOptions<T, string?> StorableText<T>(this IRuleBuilder<T, string?> rule, int maximumLength) =>
        rule.NotEmpty()
            .MaximumLength(maximumLength)
            .Must(text => text is null || IsStorable(text))
            .WithMessage(ErrorTexts.UnstorableText);

    /// <summary>The database takes neither the null character nor half a surrogate pair.</summary>
    private static bool IsStorable(string text)
    {
        for (var index = 0; index < text.Length; index++)
        {
            if (char.IsSurrogatePair(text, index))
            {
                index++;
            }
            else if (text[index] == '\0' || char.IsSurrogate(text[index]))
            {
                return false;
            }
        }

        return true;
    }
}
