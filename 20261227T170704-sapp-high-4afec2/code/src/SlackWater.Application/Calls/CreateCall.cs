using FluentValidation;
using SlackWater.Application.Common;
using SlackWater.Application.Harbour;
using SlackWater.Domain;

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
    public CreateCallValidator()
    {
        RuleFor(command => command.VesselName).StorableText(100);
        RuleFor(command => command.Length).GreaterThan(0);
        RuleFor(command => command.Draught).GreaterThan(0);
        RuleFor(command => command.StayMinutes).InclusiveBetween(30, 20160);
        RuleFor(command => command.Priority).InclusiveBetween(1, 5);
    }
}

internal sealed class CreateCallHandler(IHarbourStore store, TimeProvider clock) : IRequestHandler<CreateCallCommand, CallResponse>
{
    public Task<Result<CallResponse>> HandleAsync(CreateCallCommand request, CancellationToken cancellationToken) =>
        store.ChangeAsync<CallResponse>(
            _ =>
            {
                var call = new ShipCall
                {
                    VesselName = request.VesselName,
                    Length = request.Length,
                    Draught = request.Draught,
                    NeedsShorePower = request.NeedsShorePower,
                    RequestedArrival = request.RequestedArrival,
                    Stay = TimeSpan.FromMinutes(request.StayMinutes),
                    Priority = request.Priority,
                };
                call.Register(clock.GetUtcNow());
                store.Calls.Add(call);
                return Task.FromResult<Result<CallResponse>>(CallResponse.From(call));
            },
            cancellationToken);
}
