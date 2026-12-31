using FluentValidation;

namespace SlackWater.Application.Results;

internal static class Validation
{
    public static async Task<Failure?> FailureAsync<T>(this IValidator<T> validator, T input, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(input, cancellationToken);
        return result.IsValid ? null : new Failure(FailureKind.Invalid, ErrorTexts.InvalidInput) { Errors = result.ToDictionary() };
    }

    /// <summary>A text of a bounded length that the database can store.</summary>
    public static IRuleBuilderOptions<T, string?> Text<T>(this IRuleBuilder<T, string?> rule, int longest) => rule
        .NotNull()
        .Length(1, longest)
        .Must(text => text?.Contains('\0', StringComparison.Ordinal) != true).WithMessage(ErrorTexts.NulCharacter);
}
