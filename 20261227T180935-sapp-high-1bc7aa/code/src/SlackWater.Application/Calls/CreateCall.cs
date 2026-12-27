using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record CreateCallCommand(
    string VesselName,
    decimal Length,
    decimal Draught,
    bool NeedsShorePower,
    DateTimeOffset RequestedArrival,
    int StayMinutes)
{
    public int Priority { get; init; } = 1;
}

public sealed class CreateCallValidator : AbstractValidator<CreateCallCommand>
{
    public CreateCallValidator()
    {
        RuleFor(command => command.VesselName).StorableText(100);
        RuleFor(command => command.Length).GreaterThan(0);
        RuleFor(command => command.Draught).GreaterThan(0);
        RuleFor(command => command.StayMinutes).InclusiveBetween(30, 20160);
        RuleFor(command => command.Priority).InclusiveBetween(1, 5);
    }
}

public sealed class CreateCallHandler(IHarbourDb db, TimeProvider time, IValidator<CreateCallCommand> validator)
    : ValidatedHandler<CreateCallCommand, CallResponse>(validator)
{
    protected override async Task<Result<CallResponse>> ExecuteAsync(CreateCallCommand request, CancellationToken cancellationToken)
    {
        var visit = new Visit(
            Guid.NewGuid(),
            request.Length,
            request.Draught,
            request.NeedsShorePower,
            request.RequestedArrival,
            TimeSpan.FromMinutes(request.StayMinutes));
        var created = ShipCall.Create(request.VesselName, visit, request.Priority, time.GetUtcNow());
        db.Record(created);
        await db.SaveChangesAsync(cancellationToken);
        return new Success<CallResponse>(CallResponse.Of(created.Call));
    }
}
