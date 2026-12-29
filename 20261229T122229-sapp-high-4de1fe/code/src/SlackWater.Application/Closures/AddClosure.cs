using System.Linq.Expressions;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset? From, DateTimeOffset? To, string? Reason);

public sealed record ClosureResponse(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason)
{
    public static Expression<Func<ClosureEntity, ClosureResponse>> Projection { get; } =
        closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason);
}

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

internal sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    public AddClosureValidator()
    {
        RuleFor(command => command.From).NotNull();
        RuleFor(command => command.To).NotNull().GreaterThan(command => command.From);
        RuleFor(command => command.Reason).Text(200);
    }
}

public sealed class AddClosureHandler(
    IValidator<AddClosureCommand> validator, IHarbourStore store, HarbourReader reader, CallJournal journal)
{
    public async Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand command, CancellationToken cancellationToken)
    {
        if (await validator.FailureOfAsync(command, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        await using var transaction = await store.BeginExclusiveAsync(cancellationToken);
        var closure = new ClosureEntity
        {
            PublicId = Guid.NewGuid(),
            From = command.From!.Value,
            To = command.To!.Value,
            Reason = command.Reason!,
        };
        store.Closures.Add(closure);
        var affected = await AffectedAsync(closure, cancellationToken);
        foreach (var call in affected)
        {
            call.RequireReplan();
            journal.Record(call, CallEventKind.ClosureAffected, EventDetails.ClosureAffected(closure.Reason));
        }

        await store.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new AddClosureResponse(
            new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason),
            [.. affected.Select(CallResponse.From)]);
    }

    private async Task<IReadOnlyList<CallEntity>> AffectedAsync(ClosureEntity closure, CancellationToken cancellationToken)
    {
        var rules = await reader.RulesAsync(cancellationToken);
        var margin = rules.Max(version => version.Transit);
        var near = await store.Calls
            .Where(HarbourQueries.PlannedBetween(closure.From.Shift(-margin), closure.To.Shift(margin)))
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);
        var period = new Closure(closure.From, closure.To, closure.Reason);

        return
        [
            .. near.Where(call => StayTiming.TransitOverlaps(
                rules, new PlannedStay(call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, call.Stay), period)),
        ];
    }
}
