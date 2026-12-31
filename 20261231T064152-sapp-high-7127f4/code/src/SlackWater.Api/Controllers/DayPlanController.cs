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
        [FromServices] UseCase<ProposeDayPlanQuery, DayPlanResponse> useCase,
        CancellationToken cancellationToken) =>
        (await useCase.RunAsync(new ProposeDayPlanQuery(), cancellationToken)).ToAnswer();

    [HttpPut]
    public async Task<ActionResult<SaveDayPlanResponse>> Save(
        SaveDayPlanCommand command,
        [FromServices] UseCase<SaveDayPlanCommand, SaveDayPlanResponse> useCase,
        CancellationToken cancellationToken) =>
        (await useCase.RunAsync(command, cancellationToken)).ToAnswer();
}
