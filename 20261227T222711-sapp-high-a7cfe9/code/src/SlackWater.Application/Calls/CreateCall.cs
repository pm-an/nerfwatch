using FluentValidation;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Common;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Calls;

public sealed record CreateCallCommand(
    string VesselName,
    decimal Length,
    decimal Draught,
    bool NeedsShorePower,
    DateTimeOffset RequestedArrival,
    int StayMinutes,
    int Priority = 1);

public sealed class CreateCallValidator : AbstractValidator<CreateCallCommand>
{
    public CreateCallValidator()
    {
        RuleFor(command => command.VesselName).Storable(100);
        RuleFor(command => command.Length).GreaterThan(0);
        RuleFor(command => command.Draught).GreaterThan(0);
        RuleFor(command => command.StayMinutes).InclusiveBetween(30, 20160);
        RuleFor(command => command.Priority).InclusiveBetween(1, 5);
    }
}

public sealed class CreateCallHandler(IValidator<CreateCallCommand> validator, IHarbourDbContext db, CallJournal journal)
{
    public async Task<Result<CallResponse>> HandleAsync(CreateCallCommand command, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToFailure();
        }

        var visit = new Visit(
            Guid.NewGuid(),
            command.Length,
            command.Draught,
            command.NeedsShorePower,
            command.RequestedArrival,
            TimeSpan.FromMinutes(command.StayMinutes));
        var call = ShipCall.Register(visit, command.VesselName, command.Priority);
        db.Calls.Add(call);
        journal.Record(call, CallEventKind.Created);
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}
