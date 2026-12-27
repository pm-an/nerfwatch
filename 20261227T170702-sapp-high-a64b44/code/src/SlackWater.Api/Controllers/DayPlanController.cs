using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlans;

namespace SlackWater.Api.Controllers;

[Route(Routes.DayPlan)]
public sealed class DayPlanController : HarbourController
{
    [HttpGet]
    public Task<ActionResult<DayPlanResponse>> ProposeAsync(
        [FromServices] IHandler<ProposeDayPlanQuery, DayPlanResponse> handler, CancellationToken cancellationToken) =>
        SendAsync(handler, new ProposeDayPlanQuery(), cancellationToken);

    [HttpPut]
    public Task<ActionResult<SaveDayPlanResponse>> SaveAsync(
        SaveDayPlanCommand command,
        [FromServices] IHandler<SaveDayPlanCommand, SaveDayPlanResponse> handler,
        CancellationToken cancellationToken) =>
        SendAsync(handler, command, cancellationToken);
}
