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
    public AddClosureValidator()
    {
        RuleFor(command => command.From).LessThan(command => command.To).WithMessage(InputTexts.PeriodOrder);
        RuleFor(command => command.Reason).StorableText(200);
    }
}

internal sealed class AddClosureHandler(ISlackWaterDb db, HarbourReader harbour, CallJournal journal, TimeProvider clock)
    : IUseCase<AddClosureCommand, AddClosureResponse>
{
    public Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand request, CancellationToken cancellationToken) =>
        db.ChangeHarbourAsync(token => AddAsync(request, token), cancellationToken);

    private async Task<Result<AddClosureResponse>> AddAsync(AddClosureCommand request, CancellationToken cancellationToken)
    {
        var added = new HarbourClosure
        {
            PublicId = Guid.NewGuid(),
            From = request.From,
            To = request.To,
            Reason = request.Reason,
        };
        db.Closures.Add(added);

        var closure = added.ToClosure();
        var affected = await AffectedByAsync(closure, cancellationToken);
        var now = clock.GetUtcNow();
        foreach (var call in affected)
        {
            journal.Record(call.LosePlanTo(closure, now));
        }

        await db.SaveChangesAsync(cancellationToken);
        return new AddClosureResponse(
            new ClosureResponse(added.PublicId, added.From, added.To, added.Reason),
            affected.ConvertAll(CallResponse.From));
    }

    private async Task<List<ShipCall>> AffectedByAsync(Closure closure, CancellationToken cancellationToken)
    {
        var rules = await harbour.RulesAsync(cancellationToken);
        var nearby = await harbour.PlannedAround(closure.From, closure.To, rules)
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);
        var closed = Period.Between(closure.From, closure.To);
        return nearby.FindAll(call => call.PassageUnder(rules)?.UsesChannelDuring(closed) == true);
    }
}
