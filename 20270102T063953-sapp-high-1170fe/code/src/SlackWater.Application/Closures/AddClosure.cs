using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

internal sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    private const int LongestReason = 200;

    public AddClosureValidator()
    {
        RuleFor(command => command.From).LessThan(command => command.To).WithMessage(InputErrors.PeriodBackwards);
        RuleFor(command => command.Reason).Text(LongestReason);
    }
}

internal sealed class AddClosureHandler(IHarbourStore store, HarbourReader harbour, TimeProvider time)
    : IHandler<AddClosureCommand, AddClosureResponse>
{
    public async Task<Outcome<AddClosureResponse>> HandleAsync(AddClosureCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await store.BeginExclusiveAsync(cancellationToken);
        var closure = new HarbourClosure(Guid.NewGuid(), request.From, request.To, request.Reason);
        store.Closures.Add(closure);

        var affected = await FindAffectedAsync(new Period(request.From, request.To), cancellationToken);
        var now = time.GetUtcNow();
        foreach (var call in affected)
        {
            call.LosePlanToClosure(request.Reason, now);
        }

        await store.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new AddClosureResponse(ClosureResponse.Of(closure), [.. affected.Select(CallResponse.From)]);
    }

    private async Task<List<ShipCall>> FindAffectedAsync(Period closed, CancellationToken cancellationToken)
    {
        var versions = await store.Rules.AsNoTracking().ToListAsync(cancellationToken);
        var rules = new RuleBook(versions);
        var near = await harbour.PlannedCallsNear(closed, versions)
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);
        return [.. near.Where(call =>
            rules.TimesOf(call.PlannedArrival!.Value, TimeSpan.FromMinutes(call.StayMinutes)).PassesDuring(closed))];
    }
}
