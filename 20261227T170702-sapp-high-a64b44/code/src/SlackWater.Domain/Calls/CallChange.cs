namespace SlackWater.Domain.Calls;

/// <summary>What happened to a call, for its history and for others who want to know.</summary>
public sealed record CallChange(CallEventKind Kind, string Details);
