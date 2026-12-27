using System.Linq.Expressions;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Entities;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record ClosureResponse(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason)
{
    public static Expression<Func<HarbourClosure, ClosureResponse>> Projection { get; } =
        closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason);
}

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

internal sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    private const int LongestReason = 200;

    public AddClosureValidator()
    {
        RuleFor(command => command.From).LessThan(command => command.To).WithMessage(ErrorMessages.StartBeforeEnd);
        RuleFor(command => command.Reason).Text(LongestReason);
    }
}

public sealed class AddClosureHandler(ISlackWaterDb db, IValidator<AddClosureCommand> validator, TimeProvider clock)
{
    public async Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return Failure.Invalid(validation);
        }

        await using var change = await db.BeginPlanChangeAsync(cancellationToken);
        var closure = new HarbourClosure { From = command.From, To = command.To, Reason = command.Reason };
        db.Closures.Add(closure);
        var affected = await FindHitCallsAsync(closure, cancellationToken);
        var now = clock.GetUtcNow();
        foreach (var call in affected)
        {
            db.Record(call, call.NeedReplan(), now);
        }

        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return new AddClosureResponse(
            new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason),
            [.. affected.Select(CallResponse.From)]);
    }

    private async Task<ShipCall[]> FindHitCallsAsync(HarbourClosure closure, CancellationToken cancellationToken)
    {
        var timetable = new Timetable(await db.Rules.AsNoTracking().ToListAsync(cancellationToken));
        var earliest = closure.From.Shift(-timetable.LongestTransit);
        var latest = closure.To.Shift(timetable.LongestTransit);
        var near = await db.Calls
            .Where(call => call.Status == CallStatus.Planned && call.PlannedArrival < latest && call.PlannedDeparture > earliest)
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);
        return [.. near.Where(call => timetable.TransitsOverlap(call.PlannedArrival!.Value, call.Stay, closure.From, closure.To))];
    }
}
