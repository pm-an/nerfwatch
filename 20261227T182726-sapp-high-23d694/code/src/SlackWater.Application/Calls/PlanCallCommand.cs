namespace SlackWater.Application.Calls;

public sealed record PlanCallCommand(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);
