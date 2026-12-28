using FluentValidation;

namespace SlackWater.Application.Common;

internal static class Validation
{
    public static Failure? Failure<T>(this IValidator<T> validator, T request)
    {
        var result = validator.Validate(request);
        return result.IsValid ? null : Common.Failure.Invalid(result.ToDictionary());
    }

    /// <summary>Text of 1 to <paramref name="maximum"/> characters that the database can hold.</summary>
    public static IRuleBuilderOptions<T, string?> StoredText<T>(this IRuleBuilder<T, string?> rule, int maximum) =>
        rule.NotNull()
            .Length(1, maximum)
            .Must(text => text is null || !text.Contains('\0', StringComparison.Ordinal))
            .WithMessage(ErrorTexts.UnstorableText);
}
