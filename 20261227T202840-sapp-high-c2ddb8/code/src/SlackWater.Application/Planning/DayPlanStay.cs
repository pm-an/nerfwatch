namespace SlackWater.Application.Planning;

public sealed record DayPlanStay(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);
