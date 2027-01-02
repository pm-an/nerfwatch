using FluentValidation;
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

internal sealed class CreateCallValidator : AbstractValidator<CreateCallCommand>
{
    private const int LongestName = 100;

    public CreateCallValidator()
    {
        RuleFor(command => command.VesselName).Text(LongestName);
        RuleFor(command => command.Length).GreaterThan(0);
        RuleFor(command => command.Draught).GreaterThan(0);
        RuleFor(command => command.StayMinutes).InclusiveBetween(30, 20160);
        RuleFor(command => command.Priority).InclusiveBetween(1, 5);
    }
}

internal sealed class CreateCallHandler(IHarbourStore store, TimeProvider time) : IHandler<CreateCallCommand, CallResponse>
{
    public async Task<Outcome<CallResponse>> HandleAsync(CreateCallCommand request, CancellationToken cancellationToken)
    {
        var visit = new Visit(
            Guid.NewGuid(),
            request.Length,
            request.Draught,
            request.NeedsShorePower,
            request.RequestedArrival,
            TimeSpan.FromMinutes(request.StayMinutes));
        var call = new ShipCall(request.VesselName, visit, request.Priority, time.GetUtcNow());
        store.Calls.Add(call);
        await store.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}
