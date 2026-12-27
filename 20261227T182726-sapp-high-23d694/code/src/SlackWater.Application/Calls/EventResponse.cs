using SlackWater.Domain;

namespace SlackWater.Application.Calls;

public sealed record EventResponse(DateTimeOffset At, CallEventKind Kind, string Details);
