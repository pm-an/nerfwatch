namespace SlackWater.Application.DayPlan;

public sealed record DayPlanStay(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);
