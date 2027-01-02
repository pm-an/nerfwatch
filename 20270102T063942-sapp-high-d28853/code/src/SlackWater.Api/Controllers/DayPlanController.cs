using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.DayPlans;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.DayPlan)]
public sealed class DayPlanController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<DayPlanResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<DayPlanResponse>> Propose(
        [FromServices] ProposeDayPlanHandler handler, CancellationToken cancellationToken) =>
        this.Answer(await handler.HandleAsync(new ProposeDayPlanQuery(), cancellationToken));

    [HttpPut]
    [ProducesResponseType<SaveDayPlanResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SaveDayPlanResponse>> Save(
        SaveDayPlanCommand command, [FromServices] SaveDayPlanHandler handler, CancellationToken cancellationToken) =>
        this.Answer(await handler.HandleAsync(command, cancellationToken));
}
