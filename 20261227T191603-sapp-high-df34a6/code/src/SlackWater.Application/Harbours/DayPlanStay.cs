namespace SlackWater.Application.Harbours;

public sealed record DayPlanStay(Guid CallId, string Berth, DateTimeOffset Arrival, int ExpectedRevision);
