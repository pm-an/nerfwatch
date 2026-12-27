using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record ClosureResponse(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

public sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    public AddClosureValidator()
    {
        RuleFor(command => command.From).LessThan(command => command.To).WithMessage(ErrorTexts.StartNotBeforeEnd);
        RuleFor(command => command.Reason).StorableText(200);
    }
}

public sealed class AddClosureHandler(IHarbourDb db, TimeProvider time, IValidator<AddClosureCommand> validator)
    : ValidatedHandler<AddClosureCommand, AddClosureResponse>(validator)
{
    protected override Task<Result<AddClosureResponse>> ExecuteAsync(AddClosureCommand request, CancellationToken cancellationToken) =>
        db.ChangeAsync(() => AddAsync(new Closure(request.From, request.To, request.Reason), cancellationToken), cancellationToken);

    private async Task<Result<AddClosureResponse>> AddAsync(Closure closure, CancellationToken cancellationToken)
    {
        var stored = new HarbourClosure { PublicId = Guid.NewGuid(), From = closure.From, To = closure.To, Reason = closure.Reason };
        db.Closures.Add(stored);

        var rules = await db.HarbourRules.AsNoTracking().ToListAsync(cancellationToken);
        var nearby = await db.Calls
            .PlannedNear(rules, closure.From, closure.To)
            .OrderBy(call => call.PlannedArrival)
            .ThenBy(call => call.Id)
            .ToListAsync(cancellationToken);
        var affected = nearby
            .Where(call => call is { PlannedBerth: { } berth, PlannedArrival: { } arrival }
                && HarbourTraffic.IsBlockedBy(rules, new PlannedStay(call.PublicId, berth, arrival, call.Stay), closure))
            .ToList();
        var now = time.GetUtcNow();
        affected.ForEach(call => db.Record(call.LosePlanTo(closure, now)));

        await db.SaveChangesAsync(cancellationToken);
        return new Success<AddClosureResponse>(new AddClosureResponse(
            new ClosureResponse(stored.PublicId, stored.From, stored.To, stored.Reason),
            [.. affected.Select(CallResponse.Of)]));
    }
}
