using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Harbours;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

public sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    private const int LongestReason = 200;

    public AddClosureValidator()
    {
        RuleFor(command => command.From).LessThan(command => command.To).WithMessage(ErrorTexts.StartBeforeEnd);
        RuleFor(command => command.Reason).StorableText(LongestReason);
    }
}

public sealed class AddClosureHandler(ISlackWaterDb db, HarbourReader harbour, TimeProvider clock)
    : IHandler<AddClosureCommand, AddClosureResponse>
{
    public async Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand command, CancellationToken cancellationToken)
    {
        await using var change = await db.BeginHarbourChangeAsync(cancellationToken);
        var closure = new HarbourClosure(Guid.NewGuid(), command.From, command.To, command.Reason);
        db.Closures.Add(closure);

        var rules = await harbour.RulesAsync(cancellationToken);
        var closed = Period.Between(command.From, command.To);
        var near = await harbour.PlannedNear(command.From, command.To, rules)
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);
        var affected = near.Where(call => call.PlannedTimes(rules)?.UsesChannelDuring(closed) == true).ToList();
        var now = clock.GetUtcNow();
        foreach (var call in affected)
        {
            call.LoseSlotTo(closure, now);
        }

        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return new AddClosureResponse(
            new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason),
            [.. affected.Select(CallResponse.From)]);
    }
}
