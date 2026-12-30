using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.DayPlans;

namespace SlackWater.Api.Controllers;

[Route(Routes.DayPlan)]
public sealed class DayPlanController : ApiController
{
    [HttpGet]
    public async Task<ActionResult<DayPlanResponse>> Propose(
        [FromServices] ProposeDayPlanHandler handler, CancellationToken cancellationToken) =>
        Answer(await handler.HandleAsync(new ProposeDayPlanQuery(), cancellationToken));

    [HttpPut]
    public async Task<ActionResult<SaveDayPlanResponse>> Save(
        SaveDayPlanCommand command, [FromServices] SaveDayPlanHandler handler, CancellationToken cancellationToken) =>
        Answer(await handler.HandleAsync(command, cancellationToken));
}
