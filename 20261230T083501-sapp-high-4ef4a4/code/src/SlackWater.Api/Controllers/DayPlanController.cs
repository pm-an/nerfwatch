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
    public async Task<ActionResult<DayPlanResponse>> Propose(
        [FromServices] IHandler<GetDayPlanQuery, DayPlanResponse> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetDayPlanQuery(), cancellationToken)).ToAnswer(this);

    [HttpPut]
    public async Task<ActionResult<SaveDayPlanResponse>> Save(
        SaveDayPlanCommand command,
        [FromServices] IHandler<SaveDayPlanCommand, SaveDayPlanResponse> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(command, cancellationToken)).ToAnswer(this);
}
