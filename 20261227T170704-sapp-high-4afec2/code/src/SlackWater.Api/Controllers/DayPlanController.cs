using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.DayPlan)]
public sealed class DayPlanController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<DayPlanResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Propose(
        [FromServices] IRequestHandler<ProposeDayPlanQuery, DayPlanResponse> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new ProposeDayPlanQuery(), cancellationToken)).ToAnswer();

    [HttpPut]
    [ProducesResponseType<SaveDayPlanResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Save(
        SaveDayPlanCommand command,
        [FromServices] IRequestHandler<SaveDayPlanCommand, SaveDayPlanResponse> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(command, cancellationToken)).ToAnswer();
}
