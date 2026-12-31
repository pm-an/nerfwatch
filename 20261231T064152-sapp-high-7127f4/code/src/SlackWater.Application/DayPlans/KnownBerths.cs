using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;

namespace SlackWater.Application.DayPlans;

internal static class KnownBerths
{
    public static IRuleBuilderOptions<T, string> KnownBerth<T>(this IRuleBuilder<T, string> rule, IHarbourDb db) =>
        rule.MustAsync(async (code, cancellationToken) => (await ReadCodesAsync(db, cancellationToken)).Contains(code))
            .WithMessage(ErrorTexts.UnknownBerth);

    /// <summary>All codes, so that a code from a request is compared here and never has to be text that PostgreSQL can store.</summary>
    public static Task<HashSet<string>> ReadCodesAsync(IHarbourDb db, CancellationToken cancellationToken) =>
        db.Berths.Select(berth => berth.Code).ToHashSetAsync(cancellationToken);
}
