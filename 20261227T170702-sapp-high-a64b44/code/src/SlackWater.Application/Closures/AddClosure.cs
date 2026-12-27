using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

internal sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    private const int LongestReason = 200;

    public AddClosureValidator()
    {
        RuleFor(command => command.From).LessThan(command => command.To).WithMessage(ErrorTexts.EndBeforeStart);
        RuleFor(command => command.Reason).MustBeText(LongestReason);
    }
}

internal sealed class AddClosureHandler(IHarbourDb db, HarbourReader harbour) : IHandler<AddClosureCommand, AddClosureResponse>
{
    public async Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand request, CancellationToken cancellationToken)
    {
        await using var change = await db.BeginPlanChangeAsync(cancellationToken);
        var closure = new StoredClosure(Guid.NewGuid(), request.From, request.To, request.Reason);
        db.Closures.Add(closure);

        var affected = ClosureEffect.AffectedCalls(await harbour.ReadAsync(cancellationToken), closure.ToClosure()).ToArray();
        var calls = await db.Calls
            .Where(call => affected.Contains(call.PublicId))
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);
        foreach (var call in calls)
        {
            call.LoseSlotTo(closure.ToClosure());
        }

        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return new AddClosureResponse(
            new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason), [.. calls.Select(CallResponse.From)]);
    }
}
