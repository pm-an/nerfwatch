using FluentValidation;

namespace SlackWater.Application.Common;

internal static class ValidationRules
{
    private const char StringEnd = '\0';

    // A year of room at both ends of the calendar lets every rule add its hours and days without a check.
    private static readonly DateTimeOffset Earliest = DateTimeOffset.MinValue.AddYears(1);
    private static readonly DateTimeOffset Latest = DateTimeOffset.MaxValue.AddYears(-1);

    public static IRuleBuilderOptions<T, DateTimeOffset> SupportedTime<T>(this IRuleBuilder<T, DateTimeOffset> rule) =>
        rule.InclusiveBetween(Earliest, Latest).WithMessage(ErrorTexts.UnsupportedTime);

    public static IRuleBuilderOptions<T, string> Text<T>(this IRuleBuilder<T, string> rule, int longest) =>
        rule.NotEmpty()
            .MaximumLength(longest)
            .Must(text => !text.Contains(StringEnd, StringComparison.Ordinal)).WithMessage(ErrorTexts.UnsupportedText);
}
