using System.Linq.Expressions;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record ClosureResponse(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason)
{
    public static readonly Expression<Func<HarbourClosure, ClosureResponse>> Projection =
        closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason);
}

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

internal sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    public AddClosureValidator()
    {
        RuleFor(command => command.From).LessThan(command => command.To);
        RuleFor(command => command.Reason).Length(1, 200).Storable();
    }
}

public sealed class AddClosureHandler(
    ISlackWaterDb db,
    IValidator<AddClosureCommand> validator,
    CallJournal journal)
{
    public async Task<Result<AddClosureResponse>> HandleAsync(
        AddClosureCommand command,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Failures.Invalid(validation);
        }

        return await db.RunExclusivelyAsync(() => AddAsync(command, cancellationToken), cancellationToken);
    }

    private async Task<Result<AddClosureResponse>> AddAsync(
        AddClosureCommand command,
        CancellationToken cancellationToken)
    {
        var closure = new HarbourClosure(Guid.NewGuid(), command.From, command.To, command.Reason);
        db.Closures.Add(closure);
        var affected = await BlockedCallsAsync(closure, cancellationToken);
        foreach (var call in affected)
        {
            call.RequireReplan();
            journal.Record(call, CallEventKind.ClosureAffected);
        }

        await db.SaveChangesAsync(cancellationToken);
        return new AddClosureResponse(
            new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason),
            [.. affected.Select(CallResponse.From)]);
    }

    private async Task<List<ShipCall>> BlockedCallsAsync(HarbourClosure closure, CancellationToken cancellationToken)
    {
        var rules = await db.Rules.AsNoTracking().ToListAsync(cancellationToken);
        var transit = rules.Max(version => version.Transit);
        var from = closure.From.Shift(-transit);
        var to = closure.To.Shift(transit);
        var near = await db.Calls
            .Where(call => call.Status == CallStatus.Planned
                && call.PlannedArrival < to
                && call.PlannedArrival!.Value.AddMinutes(call.StayMinutes) > from)
            .OrderBy(call => call.PlannedArrival)
            .ThenBy(call => call.Id)
            .ToListAsync(cancellationToken);
        return [.. near.Where(call => call.IsBlockedBy(closure.ToClosure(), rules))];
    }
}
