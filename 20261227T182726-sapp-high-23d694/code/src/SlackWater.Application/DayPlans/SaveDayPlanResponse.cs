using SlackWater.Application.Calls;

namespace SlackWater.Application.DayPlans;

public sealed record SaveDayPlanResponse(IReadOnlyList<CallResponse> Calls);
