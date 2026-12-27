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
    public AddClosureValidator()
    {
        RuleFor(command => command.From).LessThan(command => command.To).WithMessage(ErrorTexts.PeriodReversed);
        RuleFor(command => command.Reason).StorableText(200);
    }
}

internal sealed class AddClosureHandler(IHarbourStore store, TimeProvider clock) : IRequestHandler<AddClosureCommand, AddClosureResponse>
{
    public Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand request, CancellationToken cancellationToken) =>
        store.ChangeAsync<AddClosureResponse>(
            async token =>
            {
                var added = new HarbourClosure { From = request.From, To = request.To, Reason = request.Reason };
                store.Closures.Add(added);

                var closure = added.ToClosure();
                var affected = await AffectedByAsync(closure, token);
                var now = clock.GetUtcNow();
                affected.ForEach(call => call.RequireNewPlan(closure, now));
                return new AddClosureResponse(
                    new ClosureResponse(added.PublicId, added.From, added.To, added.Reason),
                    affected.ConvertAll(CallResponse.From));
            },
            cancellationToken);

    private async Task<List<ShipCall>> AffectedByAsync(Closure closure, CancellationToken cancellationToken)
    {
        var rules = await store.Rules.AsNoTracking().ToListAsync(cancellationToken);
        var inHarbour = await store.PlannedDuring(closure.From, closure.To)
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);
        return inHarbour.FindAll(call =>
            call.CurrentStay is { } stay && ClosureImpact.Affects(closure, stay, rules));
    }
}
