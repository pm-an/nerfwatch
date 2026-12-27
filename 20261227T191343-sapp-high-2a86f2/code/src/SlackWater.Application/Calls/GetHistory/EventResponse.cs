using SlackWater.Domain.Calls;

namespace SlackWater.Application.Calls.GetHistory;

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);
