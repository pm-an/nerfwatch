using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.DayPlans;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.DayPlan)]
public sealed class DayPlanController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DayPlanResponse>> ProposeAsync(
        [FromServices] ProposeDayPlanHandler handler, CancellationToken cancellationToken) =>
        await handler.HandleAsync(cancellationToken);

    [HttpPut]
    public async Task<ActionResult<SaveDayPlanResponse>> SaveAsync(
        SaveDayPlanCommand command, [FromServices] SaveDayPlanHandler handler, CancellationToken cancellationToken) =>
        this.ToResult(await handler.HandleAsync(command, cancellationToken));
}
