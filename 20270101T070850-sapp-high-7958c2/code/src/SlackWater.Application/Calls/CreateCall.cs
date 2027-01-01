using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain;
using SlackWater.Domain.Calls;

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

internal sealed class CreateCallValidator : AbstractValidator<CreateCallCommand>
{
    public CreateCallValidator()
    {
        RuleFor(command => command.VesselName).IsPlainText(100);
        RuleFor(command => command.Length).GreaterThan(0);
        RuleFor(command => command.Draught).GreaterThan(0);
        RuleFor(command => command.StayMinutes).InclusiveBetween(30, 20160);
        RuleFor(command => command.Priority).InclusiveBetween(1, 5);
    }
}

internal sealed class CreateCallHandler(IHarbourDb db, TimeProvider clock) : IHandler<CreateCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(CreateCallCommand request, CancellationToken cancellationToken)
    {
        var visit = new Visit(
            Guid.NewGuid(),
            request.Length,
            request.Draught,
            request.NeedsShorePower,
            request.RequestedArrival,
            TimeSpan.FromMinutes(request.StayMinutes));
        var call = ShipCall.Create(request.VesselName, visit, request.Priority, clock.GetUtcNow());
        db.Calls.Add(call);
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.For(call);
    }
}
