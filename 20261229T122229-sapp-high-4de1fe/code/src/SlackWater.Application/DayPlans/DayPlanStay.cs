namespace SlackWater.Application.DayPlans;

public sealed record DayPlanStay(Guid? CallId, string? Berth, DateTimeOffset? Arrival, int? ExpectedRevision);
