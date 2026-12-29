using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

internal sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    private const int LongestReason = 200;

    public AddClosureValidator()
    {
        RuleFor(closure => closure.To).GreaterThan(closure => closure.From).WithMessage(InputErrors.EndBeforeStart);
        RuleFor(closure => closure.Reason).IsText(LongestReason);
    }
}

internal sealed class AddClosureHandler(IHarbourDb db, TimeProvider clock) : IHandler<AddClosureCommand, AddClosureResponse>
{
    public Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand request, CancellationToken cancellationToken) =>
        db.InTurnAsync(turn => AddAsync(request, turn), cancellationToken);

    private async Task<Result<AddClosureResponse>> AddAsync(AddClosureCommand request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var stored = new HarbourClosure
        {
            PublicId = Guid.CreateVersion7(now),
            From = request.From,
            To = request.To,
            Reason = request.Reason,
        };
        db.Closures.Add(stored);

        var closure = stored.ToClosure();
        var affectedIds = ClosureImpact.AffectedStays(await db.ReadStateAsync(cancellationToken), closure)
            .Select(stay => stay.CallId)
            .ToList();
        var affectedCalls = await db.Calls
            .Where(call => affectedIds.Contains(call.PublicId))
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);
        foreach (var call in affectedCalls)
        {
            db.Record(call.LoseSlotTo(closure, now));
        }

        await db.SaveChangesAsync(cancellationToken);
        return new AddClosureResponse(ClosureResponse.Of(stored), [.. affectedCalls.Select(CallResponse.Of)]);
    }
}
