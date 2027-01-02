using FluentValidation;

namespace SlackWater.Application.Common;

internal static class InputErrors
{
    public const string PeriodBackwards = "The start must be before the end.";
    public const string PeriodTooLong = "The period is at most 31 days.";
    public const string UnknownBerth = "There is no berth with this code.";
    public const string NoStays = "A day plan needs at least one stay.";
    public const string CallTwice = "A call can appear only once.";

    private const string UnstorableText = "The text contains a character that cannot be stored.";

    /// <summary>The database refuses the null character in a text.</summary>
    public static IRuleBuilderOptions<T, string> Text<T>(this IRuleBuilder<T, string> rule, int longest) =>
        rule.NotEmpty().MaximumLength(longest).Must(text => !text.Contains('\0', StringComparison.Ordinal)).WithMessage(UnstorableText);
}
