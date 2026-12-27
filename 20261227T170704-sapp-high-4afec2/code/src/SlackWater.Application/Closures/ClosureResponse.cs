namespace SlackWater.Application.Closures;

public sealed record ClosureResponse(Guid Id, DateTimeOffset From, DateTimeOffset To, string Reason);
