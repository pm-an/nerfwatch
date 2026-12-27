namespace SlackWater.Application.Closures;

public sealed record AddClosureCommand(DateTimeOffset From, DateTimeOffset To, string Reason);
