using System.Linq.Expressions;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record ClosureResponse(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason)
{
    public static Expression<Func<HarbourClosure, ClosureResponse>> Projection { get; } =
        closure => new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason);
}

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

public sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    public AddClosureValidator()
    {
        RuleFor(command => command.From).Must((command, from) => from < command.To).WithMessage(ErrorTexts.StartBeforeEnd);
        RuleFor(command => command.Reason).Storable(200);
    }
}

public sealed class AddClosureHandler(
    IValidator<AddClosureCommand> validator, IHarbourDbContext db, HarbourReader harbour, CallJournal journal)
{
    public async Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        return validation.IsValid
            ? await db.WithPlanLockAsync(() => AddAsync(command, cancellationToken), cancellationToken)
            : validation.ToFailure();
    }

    private async Task<Result<AddClosureResponse>> AddAsync(AddClosureCommand command, CancellationToken cancellationToken)
    {
        var closure = new HarbourClosure(Guid.NewGuid(), new Closure(command.From, command.To, command.Reason));
        db.Closures.Add(closure);
        var affected = await AffectedAsync(closure.ToClosure(), cancellationToken);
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

    private async Task<IReadOnlyList<ShipCall>> AffectedAsync(Closure closure, CancellationToken cancellationToken)
    {
        var rules = await harbour.RulesAsync(cancellationToken);
        var transit = rules.Max(version => version.Transit);
        var (start, end) = (closure.From.Shift(-transit), closure.To.Shift(transit));
        var near = await db.Calls
            .Where(call => call.Status == CallStatus.Planned && call.PlannedArrival < end && call.PlannedDeparture > start)
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);
        return
        [
            .. near.Where(call => PlannedStays.IsHitBy(
                rules,
                new PlannedStay(call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, TimeSpan.FromMinutes(call.StayMinutes)),
                closure)),
        ];
    }
}
