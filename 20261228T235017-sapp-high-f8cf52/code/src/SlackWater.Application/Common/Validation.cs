using FluentValidation;

namespace SlackWater.Application.Common;

internal static class Validation
{
    public static async Task<Failure?> FailureAsync<T>(this IValidator<T> validator, T input, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(input, cancellationToken);
        return result.IsValid ? null : Failure.Invalid(result.ToDictionary());
    }

    // The database cannot store a null character in text.
    public static IRuleBuilderOptions<T, string> PlainText<T>(this IRuleBuilder<T, string> rule, int longest) =>
        rule.Length(1, longest)
            .Must(text => !text.Contains('\0', StringComparison.Ordinal))
            .WithMessage(Messages.CharacterNotAllowed);
}
