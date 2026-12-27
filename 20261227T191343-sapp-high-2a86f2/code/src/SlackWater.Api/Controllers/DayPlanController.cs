using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlans.ProposeDayPlan;
using SlackWater.Application.DayPlans.SaveDayPlan;

namespace SlackWater.Api.Controllers;

[Route(Routes.DayPlan)]
public sealed class DayPlanController : HarbourController
{
    [HttpGet]
    public async Task<ActionResult<DayPlanResponse>> Propose(
        [FromServices] IHandler<ProposeDayPlanQuery, DayPlanResponse> handler,
        CancellationToken cancellationToken) =>
        Answer(await handler.HandleAsync(new ProposeDayPlanQuery(), cancellationToken));

    [HttpPut]
    public async Task<ActionResult<SaveDayPlanResponse>> Save(
        SaveDayPlanCommand command,
        [FromServices] IHandler<SaveDayPlanCommand, SaveDayPlanResponse> handler,
        CancellationToken cancellationToken) =>
        Answer(await handler.HandleAsync(command, cancellationToken));
}
