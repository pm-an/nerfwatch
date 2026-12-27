namespace SlackWater.Application.DayPlans.SaveDayPlan;

public sealed record SaveDayPlanCommand(IReadOnlyList<DayPlanStay> Stays);
