using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Abstractions;
using SlackWater.Application.DayPlans;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(ApiRoutes.DayPlan)]
public sealed class DayPlanController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DayPlanResponse>> Propose(
        IHandler<ProposeDayPlanQuery, DayPlanResponse> handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ProposeDayPlanQuery(), cancellationToken);
        return result.ToAnswer();
    }

    [HttpPut]
    public async Task<ActionResult<SaveDayPlanResponse>> Save(
        SaveDayPlanCommand command, IHandler<SaveDayPlanCommand, SaveDayPlanResponse> handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return result.ToAnswer();
    }
}
