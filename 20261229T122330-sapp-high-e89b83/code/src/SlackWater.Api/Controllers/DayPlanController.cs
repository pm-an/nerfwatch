using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;

namespace SlackWater.Api.Controllers;

[Route(Routes.DayPlan)]
public sealed class DayPlanController(
    IHandler<GetDayPlanQuery, DayPlanResponse> getDayPlan,
    IHandler<SaveDayPlanCommand, SaveDayPlanResponse> saveDayPlan) : ApiController
{
    [HttpGet]
    public async Task<ActionResult<DayPlanResponse>> GetAsync(CancellationToken cancellationToken) =>
        Answer(await getDayPlan.HandleAsync(new GetDayPlanQuery(), cancellationToken));

    [HttpPut]
    public async Task<ActionResult<SaveDayPlanResponse>> SaveAsync(SaveDayPlanCommand command, CancellationToken cancellationToken) =>
        Answer(await saveDayPlan.HandleAsync(command, cancellationToken));
}
