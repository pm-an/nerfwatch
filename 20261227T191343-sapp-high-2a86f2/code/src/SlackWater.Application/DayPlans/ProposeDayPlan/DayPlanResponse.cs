namespace SlackWater.Application.DayPlans.ProposeDayPlan;

public sealed record DayPlanResponse(IReadOnlyList<DayPlanStay> Stays, IReadOnlyList<Guid> LeftOut, int Cost);
