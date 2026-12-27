using SlackWater.Application.Abstractions;
using SlackWater.Application.Outbox;
using SlackWater.Domain;

namespace SlackWater.Application.Calls;

internal sealed class CreateCallHandler(IHarbourDb db, TimeProvider time) : IHandler<CreateCallCommand, CallResponse>
{
    public async Task<Result<CallResponse>> HandleAsync(CreateCallCommand request, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var visit = new Visit(
            Guid.CreateVersion7(now),
            request.Length,
            request.Draught,
            request.NeedsShorePower,
            request.RequestedArrival,
            TimeSpan.FromMinutes(request.StayMinutes));
        var (call, created) = ShipCall.Create(request.VesselName, visit, request.Priority, now);
        db.Calls.Add(call);
        db.Record(created);
        await db.SaveChangesAsync(cancellationToken);
        return CallResponse.From(call);
    }
}
