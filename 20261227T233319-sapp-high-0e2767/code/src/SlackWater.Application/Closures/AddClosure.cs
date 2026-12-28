using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

internal sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    private const int LongestReason = 200;

    public AddClosureValidator()
    {
        RuleFor(command => command.From).SupportedTime();
        RuleFor(command => command.To).SupportedTime();
        RuleFor(command => command.From).LessThan(command => command.To).WithMessage(ErrorTexts.EndNotAfterStart);
        RuleFor(command => command.Reason).Text(LongestReason);
    }
}

internal sealed class AddClosureHandler(ISlackWaterDb db, HarbourReader harbour, TimeProvider clock)
    : IRequestHandler<AddClosureCommand, AddClosureResponse>
{
    public async Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand request, CancellationToken cancellationToken)
    {
        await using var change = await db.BeginHarbourChangeAsync(cancellationToken);
        var closure = new Closure(request.From, request.To, request.Reason);
        var stored = new HarbourClosure(Guid.CreateVersion7(clock.GetUtcNow()), closure);
        db.Closures.Add(stored);

        var affected = await FindAffectedAsync(new Period(closure.From, closure.To), cancellationToken);
        foreach (var call in affected)
        {
            call.RequireNewPlan(closure, clock.GetUtcNow());
        }

        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);
        return new AddClosureResponse(ClosureResponse.Of(stored), [.. affected.Select(CallResponse.Of)]);
    }

    private async Task<List<ShipCall>> FindAffectedAsync(Period closed, CancellationToken cancellationToken)
    {
        var rules = await harbour.ReadRulesAsync(cancellationToken);
        var transit = HarbourReader.LongestTransit(rules);
        var nearby = await harbour
            .PlannedStaysDuring(new Period(closed.From - transit, closed.To + transit))
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);
        return nearby.FindAll(call => call.PlannedArrival is { } arrival
            && VisitTimes.At(arrival, call.ToVisit().Stay, rules.InForceAt(arrival)).UsesChannelDuring(closed));
    }
}
