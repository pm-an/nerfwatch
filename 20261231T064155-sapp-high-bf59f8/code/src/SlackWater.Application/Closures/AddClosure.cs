using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Data;
using SlackWater.Application.Harbour;
using SlackWater.Application.Results;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset? From, DateTimeOffset? To, string? Reason);

public sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    private const int LongestReason = 200;

    public AddClosureValidator()
    {
        RuleFor(command => command.From).NotNull();
        RuleFor(command => command.To).NotNull();
        RuleFor(command => command.From)
            .Must((command, from) => from < command.To).WithMessage(ErrorTexts.StartNotBeforeEnd)
            .When(command => command.From is not null && command.To is not null);
        RuleFor(command => command.Reason).Text(LongestReason);
    }
}

public sealed class AddClosureHandler(IValidator<AddClosureCommand> validator, IHarbourDb db, CallHistory history)
{
    public async Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand command, CancellationToken cancellationToken)
    {
        if (await validator.FailureAsync(command, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        await using var change = await db.BeginHarbourChangeAsync(cancellationToken);
        var closure = new ClosureEntry
        {
            PublicId = Guid.NewGuid(),
            From = command.From!.Value,
            To = command.To!.Value,
            Reason = command.Reason!,
        };
        db.Closures.Add(closure);
        var affected = await RequireReplansAsync(closure, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await change.CommitAsync(cancellationToken);

        return new AddClosureResponse(
            new ClosureResponse(closure.PublicId, closure.From, closure.To, closure.Reason),
            [.. affected.Select(CallResponse.From)]);
    }

    private async Task<List<ShipCall>> RequireReplansAsync(ClosureEntry closure, CancellationToken cancellationToken)
    {
        var rules = await db.Rules.AsNoTracking().ToListAsync(cancellationToken);
        var transit = rules.LongestTransit();
        var near = await db.Calls
            .PlannedBetween(HarbourTimes.Shift(closure.From, -transit), HarbourTimes.Shift(closure.To, transit))
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);
        var period = new Closure(closure.From, closure.To, closure.Reason);
        List<ShipCall> affected = [.. near.Where(call => HarbourTimes.TransitOverlaps(call.ToPlannedStay(), rules, period))];

        var details = EventTexts.ClosureAffected(closure.From, closure.To, closure.Reason);
        foreach (var call in affected)
        {
            call.RequireReplan();
            history.Record(call, CallEventKind.ClosureAffected, details);
        }

        return affected;
    }
}
