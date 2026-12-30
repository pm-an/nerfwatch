using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Storage;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record ClosureResponse(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

internal sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    public AddClosureValidator()
    {
        RuleFor(command => command.From).LessThan(command => command.To).WithMessage(ErrorTexts.StartNotBeforeEnd);
        RuleFor(command => command.Reason).StorableText(maximumLength: 200);
    }
}

internal sealed class AddClosureHandler(IHarbourDb db, TimeProvider clock)
    : IHandler<AddClosureCommand, AddClosureResponse>
{
    public Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand request, CancellationToken cancellationToken) =>
        db.ChangePlansAsync(token => AddAsync(request, token), cancellationToken);

    private async Task<Result<AddClosureResponse>> AddAsync(AddClosureCommand request, CancellationToken cancellationToken)
    {
        var added = new HarbourClosure(Guid.NewGuid(), request.From, request.To, request.Reason);
        db.Closures.Add(added);

        var closure = added.ToClosure();
        var affected = await FindAffectedAsync(closure, cancellationToken);
        var now = clock.GetUtcNow();
        affected.ForEach(call => call.LosePlanTo(closure, now));
        await db.SaveChangesAsync(cancellationToken);
        return new AddClosureResponse(
            new ClosureResponse(added.Id, added.From, added.To, added.Reason),
            [.. affected.Select(CallResponse.From)]);
    }

    private async Task<List<ShipCall>> FindAffectedAsync(Closure closure, CancellationToken cancellationToken)
    {
        var ruleBook = new RuleBook(await db.Rules.AsNoTracking().ToListAsync(cancellationToken));
        var present = await db.PlannedDuring(closure.From, closure.To)
            .OrderBy(call => call.PlannedArrival)
            .ThenBy(call => call.Id)
            .ToListAsync(cancellationToken);
        return present.FindAll(call => call.ToPlannedStay() is { } stay && ruleBook.IsAffectedBy(stay, closure));
    }
}
