using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace SlackWater.Application.Common;

internal static class ValidationRules
{
    /// <summary>PostgreSQL cannot store the null character in a text.</summary>
    public static IRuleBuilderOptions<T, string> StorableText<T>(this IRuleBuilder<T, string> rule, int maximumLength) =>
        rule.NotEmpty().MaximumLength(maximumLength).Must(text => !text.Contains('\0')).WithMessage(ErrorTexts.UnsupportedCharacter);

    /// <summary>Compares in memory because a code from a request may hold characters the database refuses.</summary>
    public static async Task<IReadOnlySet<string>> ReadBerthCodesAsync(this IHarbourDb db, CancellationToken cancellationToken) =>
        await db.Berths.Select(berth => berth.Code).ToHashSetAsync(cancellationToken);
}
