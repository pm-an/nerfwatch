using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;

namespace SlackWater.Application.Common;

internal static class ValidationRules
{
    public static IRuleBuilderOptions<T, string> Text<T>(this IRuleBuilder<T, string> rule, int longest) => rule
        .NotEmpty()
        .MaximumLength(longest)
        // PostgreSQL cannot store this character.
        .Must(text => !text.Contains('\0', StringComparison.Ordinal))
        .WithMessage(ErrorMessages.UnstorableText);

    public static IRuleBuilderOptions<T, IEnumerable<string>> KnownBerths<T>(this IRuleBuilder<T, IEnumerable<string>> rule, ISlackWaterDb db) => rule
        .MustAsync(async (codes, cancellationToken) =>
        {
            var known = await db.Berths.Select(berth => berth.Code).ToListAsync(cancellationToken);
            return codes.All(known.Contains);
        })
        .WithMessage(ErrorMessages.UnknownBerth);
}
