using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Harbours;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record ClosureResponse(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

internal sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    private const int LongestReason = 200;

    public AddClosureValidator()
    {
        RuleFor(command => command.Reason).StorableText(LongestReason);
        RuleFor(command => command.From).LessThan(command => command.To).WithMessage(ErrorTexts.StartNotBeforeEnd);
    }
}

internal sealed class AddClosureHandler(IHarbourDb db, TimeProvider time) : IHandler<AddClosureCommand, AddClosureResponse>
{
    public async Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand request, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var closure = new Closure(request.From, request.To, request.Reason);
        await using var change = await db.BeginHarbourChangeAsync(cancellationToken);
        var affected = await FindAffectedCallsAsync(closure, cancellationToken);
        foreach (var call in affected)
        {
            call.LosePlanTo(closure, now);
        }

        var announced = new AnnouncedClosure
        {
            PublicId = Guid.CreateVersion7(now),
            From = closure.From,
            To = closure.To,
            Reason = closure.Reason,
        };
        db.Closures.Add(announced);
        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return new AddClosureResponse(
            new ClosureResponse(announced.PublicId, announced.From, announced.To, announced.Reason),
            [.. affected.Select(CallResponse.Of)]);
    }

    private async Task<List<ShipCall>> FindAffectedCallsAsync(Closure closure, CancellationToken cancellationToken)
    {
        var stays = await db.StaysIn(new Period(closure.From, closure.To)).ToListAsync(cancellationToken);
        var rules = await db.Rules.AsNoTracking().ToListAsync(cancellationToken);
        var hit = ClosureImpact.StaysHitBy(closure, rules, stays).Select(stay => stay.CallId).ToArray();
        return await db.Calls.Where(call => hit.Contains(call.PublicId)).OrderBy(call => call.Id).ToListAsync(cancellationToken);
    }
}
