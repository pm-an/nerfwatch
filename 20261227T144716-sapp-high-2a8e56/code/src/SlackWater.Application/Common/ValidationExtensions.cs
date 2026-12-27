using FluentValidation;

namespace SlackWater.Application.Common;

internal static class ValidationExtensions
{
    /// <summary>The failure for an invalid request, or null when the request is fine.</summary>
    public static async Task<Failure.Invalid?> FindErrorsAsync<T>(this IValidator<T> validator, T request, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(request, cancellationToken);
        return result.IsValid ? null : new Failure.Invalid(result.Errors);
    }

    /// <summary>Text of 1 to the given number of characters that the database can store.</summary>
    public static IRuleBuilderOptions<T, string> IsText<T>(this IRuleBuilder<T, string> rule, int maximumLength) =>
        rule.NotEmpty()
            .MaximumLength(maximumLength)
            .Must(text => !text.Contains('\0')).WithMessage(ValidationMessages.UnsupportedCharacter);
}
