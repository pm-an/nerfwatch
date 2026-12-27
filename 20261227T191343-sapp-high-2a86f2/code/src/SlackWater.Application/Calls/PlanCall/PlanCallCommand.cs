namespace SlackWater.Application.Calls.PlanCall;

public sealed record PlanCallCommand(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);
