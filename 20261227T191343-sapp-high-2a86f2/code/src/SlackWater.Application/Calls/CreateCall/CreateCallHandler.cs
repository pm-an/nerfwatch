using SlackWater.Application.Common;
using SlackWater.Application.Data;
using SlackWater.Domain.Calls;

namespace SlackWater.Application.Calls.CreateCall;

internal sealed class CreateCallHandler(IHarbourDb db, TimeProvider clock) : IHandler<CreateCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(CreateCallCommand request, CancellationToken cancellationToken)
    {
        var wanted = new CallRequest(
            request.VesselName,
            request.Length,
            request.Draught,
            request.NeedsShorePower,
            request.RequestedArrival,
            request.StayMinutes,
            request.Priority);
        var call = ShipCall.Create(wanted, clock.GetUtcNow());
        db.Calls.Add(call);
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.Of(call);
    }
}
