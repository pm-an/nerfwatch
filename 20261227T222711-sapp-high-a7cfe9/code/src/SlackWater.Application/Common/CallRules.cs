using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Common;

internal static class CallRules
{
    /// <summary>Why the call cannot be changed by someone who read the given revision, or null.</summary>
    public static Failure? RefuseChange(ShipCall? call, int expectedRevision) => call switch
    {
        null => new Failure.NotFound(ErrorTexts.UnknownCall),
        _ when call.Revision != expectedRevision => new Failure.Conflict(ErrorTexts.StaleRevision),
        { Status: CallStatus.Cancelled } => new Failure.Conflict(ErrorTexts.CallCancelled),
        _ => null,
    };

    public static Task<List<string>> BerthCodesAsync(this IHarbourDbContext db, CancellationToken cancellationToken) =>
        db.Berths.Select(berth => berth.Code).ToListAsync(cancellationToken);

    public static Failure.Invalid ToFailure(this ValidationResult result) => new(result.ToDictionary());

    /// <summary>Text that the database can keep.</summary>
    public static IRuleBuilderOptions<T, string> Storable<T>(this IRuleBuilder<T, string> rule, int maximumLength) =>
        rule.Length(1, maximumLength)
            .Must(text => !text.Contains('\0', StringComparison.Ordinal))
            .WithMessage(ErrorTexts.ControlCharacter);
}
