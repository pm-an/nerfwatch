using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;

namespace SlackWater.Api.Controllers;

[Route(Routes.DayPlan)]
public sealed class DayPlanController : HarbourController
{
    [HttpGet]
    public async Task<ActionResult<DayPlanResponse>> Propose(
        [FromServices] IRequestHandler<GetDayPlanQuery, DayPlanResponse> handler,
        CancellationToken cancellationToken) =>
        Answer(await handler.HandleAsync(new GetDayPlanQuery(), cancellationToken));

    [HttpPut]
    public async Task<ActionResult<SaveDayPlanResponse>> Save(
        SaveDayPlanCommand command,
        [FromServices] IRequestHandler<SaveDayPlanCommand, SaveDayPlanResponse> handler,
        CancellationToken cancellationToken) =>
        Answer(await handler.HandleAsync(command, cancellationToken));
}
