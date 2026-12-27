using FluentValidation;

namespace SlackWater.Application.Results;

internal static class Validation
{
    public static async Task<Failure?> CheckAsync<T>(this IValidator<T> validator, T request, CancellationToken cancellationToken)
    {
        var outcome = await validator.ValidateAsync(request, cancellationToken);
        return outcome.IsValid ? null : Failure.Invalid(outcome.ToDictionary());
    }

    /// <summary>Text of a length in that range that the database can store.</summary>
    public static void StorableText<T>(this IRuleBuilder<T, string> rule, int maximumLength) =>
        rule.NotNull().Length(1, maximumLength).Must(IsStorable).WithMessage(Messages.NotText);

    private static bool IsStorable(string? text)
    {
        for (var i = 0; i < text?.Length; i++)
        {
            if (char.IsSurrogatePair(text, i))
            {
                i++;
            }
            else if (text[i] == '\0' || char.IsSurrogate(text[i]))
            {
                return false;
            }
        }

        return true;
    }
}
