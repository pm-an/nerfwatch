using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset? From, DateTimeOffset? To, string? Reason);

public sealed record AddClosureResponse(ClosureResponse Closure, IReadOnlyList<CallResponse> AffectedCalls);

public sealed class AddClosureValidator : AbstractValidator<AddClosureCommand>
{
    public AddClosureValidator()
    {
        RuleFor(command => command.From).NotNull();
        RuleFor(command => command.To).NotNull();
        RuleFor(command => command.From)
            .Must((command, from) => from < command.To).WithMessage(ErrorTexts.StartNotBeforeEnd)
            .When(command => command.From is not null && command.To is not null);
        RuleFor(command => command.Reason).StoredText(200);
    }
}

public sealed class AddClosureHandler(
    ISlackWaterDb db, HarbourReader reader, CallJournal journal, IValidator<AddClosureCommand> validator)
{
    public async Task<Result<AddClosureResponse>> HandleAsync(AddClosureCommand command, CancellationToken cancellationToken)
    {
        if (validator.Failure(command) is { } invalid)
        {
            return invalid;
        }

        await using var write = await db.BeginWriteAsync(cancellationToken);
        var closure = new ClosureRecord
        {
            PublicId = Guid.NewGuid(),
            From = command.From!.Value,
            To = command.To!.Value,
            Reason = command.Reason!,
        };
        db.Closures.Add(closure);

        var affected = await AffectedAsync(closure, cancellationToken);
        foreach (var call in affected)
        {
            journal.Record(call, call.AwaitReplan(), CallJournal.Closed(closure.Reason));
        }

        await db.SaveChangesAsync(cancellationToken);
        await write.CommitAsync(cancellationToken);
        return new AddClosureResponse(ClosureResponse.Of(closure), [.. affected.Select(CallResponse.From)]);
    }

    private async Task<List<ShipCall>> AffectedAsync(ClosureRecord closure, CancellationToken cancellationToken)
    {
        var rules = await reader.RulesAsync(cancellationToken);
        var near = await reader.PlannedNear(closure.From, closure.To, HarbourReader.Reach(rules))
            .OrderBy(call => call.PlannedArrival)
            .ToListAsync(cancellationToken);
        var period = new Closure(closure.From, closure.To, closure.Reason);

        return near.FindAll(call => HarbourTimes.TransitOverlaps(
            rules, HarbourReader.Stay(call.PublicId, call.PlannedBerth!, call.PlannedArrival!.Value, call.StayMinutes), period));
    }
}
