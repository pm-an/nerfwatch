using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

internal sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    public AddClosureValidator()
    {
        RuleFor(command => command.From).LessThan(command => command.To).WithMessage(ErrorTexts.PeriodOrder);
        RuleFor(command => command.Reason).IsPlainText(200);
    }
}

internal sealed class AddClosureHandler(IHarbourDb db, TimeProvider clock) : IHandler<AddClosureCommand, AddClosureResponse>
{
    public async Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginExclusiveAsync(cancellationToken);
        var announced = new AnnouncedClosure(Guid.NewGuid(), request.From, request.To, request.Reason);
        db.Closures.Add(announced);

        var closure = announced.ToClosure();
        var rules = await db.Rules.InOrderAsync(cancellationToken);
        var ruleBook = new RuleBook(rules);
        var nearby = await db.Calls
            .PlannedDuring(new Period(request.From, request.To).WidenedBy(rules.LongestTransit()))
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);
        var affected = nearby.Where(call => ruleBook.IsAffectedBy(closure, call.PlannedStay!)).ToList();
        foreach (var call in affected)
        {
            call.LosePlanTo(closure, clock.GetUtcNow());
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new AddClosureResponse(ClosureResponse.For(announced), [.. affected.Select(CallResponse.For)]);
    }
}
