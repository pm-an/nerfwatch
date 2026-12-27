using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Persistence;

namespace SlackWater.Application.Calls;

internal static class BerthRules
{
    private const string UnknownBerth = "There is no berth with this code.";

    // The codes are compared in memory: an arbitrary string from a request never reaches the database.
    public static IRuleBuilderOptions<T, string> KnownBerth<T>(this IRuleBuilder<T, string> rule, IHarbourDbContext db) =>
        rule.MustAsync(async (code, cancellationToken) =>
        {
            var codes = await db.Berths.Select(berth => berth.Code).ToListAsync(cancellationToken);
            return codes.Contains(code);
        }).WithMessage(UnknownBerth);
}
