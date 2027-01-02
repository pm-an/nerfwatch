using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record ClosureResponse(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

public sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    public AddClosureValidator()
    {
        RuleFor(command => command.From).LessThan(command => command.To);
        RuleFor(command => command.Reason).NotEmpty().MaximumLength(200).Storable();
    }
}

public sealed class AddClosureHandler(
    ISlackWaterDb db, ChangeLog changes, IVisitPlanner planner, IValidator<AddClosureCommand> validator)
{
    public async Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (await validator.FailureForAsync(command, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        await using var change = await db.BeginChangeAsync(cancellationToken);
        var closure = new ClosureEntry
        {
            PublicId = Guid.NewGuid(),
            From = command.From.ToUniversalTime(),
            To = command.To.ToUniversalTime(),
            Reason = command.Reason,
        };
        db.Closures.Add(closure);
        var affected = await ReplanAsync(closure, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return new AddClosureResponse(
            new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason), affected);
    }

    private async Task<CallResponse[]> ReplanAsync(ClosureEntry closure, CancellationToken cancellationToken)
    {
        var berths = await db.Berths.AsNoTracking().ToListAsync(cancellationToken);
        var rules = await db.Rules.AsNoTracking().ToListAsync(cancellationToken);
        var margin = HarbourReader.Margin(rules);
        var nearby = await db.Calls
            .PlannedWithin(closure.From.Shift(-margin), closure.To.Shift(margin))
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);

        // The harbour with nothing in it but this closure: what it breaks is what the closure overlaps.
        var closed = new HarbourState(berths, [], rules, [new Closure(closure.From, closure.To, closure.Reason)], []);
        var affected = nearby.Where(call => planner
            .Check(closed, call.ToVisit(), call.PlannedBerth!, call.PlannedArrival!.Value)
            .Contains(ViolationCodes.HarbourClosed));

        return [.. affected.Select(call => Replan(call, closure.Reason))];
    }

    private CallResponse Replan(ShipCall call, string reason)
    {
        call.RequireReplan();
        changes.Record(call, CallEventKind.ClosureAffected, EventTexts.Closed(reason));
        return CallResponse.From(call);
    }
}
