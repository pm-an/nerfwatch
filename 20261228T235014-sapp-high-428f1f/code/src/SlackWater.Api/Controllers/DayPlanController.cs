using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Common;
using SlackWater.Application.DayPlan;

namespace SlackWater.Api.Controllers;

[Route(Routes.DayPlan)]
public sealed class DayPlanController : ApiController
{
    [HttpGet]
    public async Task<ActionResult<DayPlanResponse>> Propose(
        [FromServices] UseCase<ProposeDayPlanQuery, DayPlanResponse> useCase,
        CancellationToken cancellationToken) =>
        Answer(await useCase.RunAsync(new ProposeDayPlanQuery(), cancellationToken));

    [HttpPut]
    public async Task<ActionResult<SaveDayPlanResponse>> Save(
        SaveDayPlanCommand command,
        [FromServices] UseCase<SaveDayPlanCommand, SaveDayPlanResponse> useCase,
        CancellationToken cancellationToken) =>
        Answer(await useCase.RunAsync(command, cancellationToken));
}
