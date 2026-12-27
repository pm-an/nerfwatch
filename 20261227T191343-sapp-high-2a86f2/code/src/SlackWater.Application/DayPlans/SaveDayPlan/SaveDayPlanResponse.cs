using SlackWater.Application.Calls;

namespace SlackWater.Application.DayPlans.SaveDayPlan;

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);
