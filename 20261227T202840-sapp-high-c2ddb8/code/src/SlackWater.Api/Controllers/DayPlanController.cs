using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Common;
using SlackWater.Application.Planning;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.DayPlan)]
public sealed class DayPlanController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DayPlanResponse>> Propose(
        [FromServices] IUseCase<ProposeDayPlanQuery, DayPlanResponse> useCase, CancellationToken cancellationToken) =>
        this.ToResponse(await useCase.HandleAsync(new ProposeDayPlanQuery(), cancellationToken));

    [HttpPut]
    public async Task<ActionResult<SaveDayPlanResponse>> Save(
        SaveDayPlanCommand command,
        [FromServices] IUseCase<SaveDayPlanCommand, SaveDayPlanResponse> useCase,
        CancellationToken cancellationToken) =>
        this.ToResponse(await useCase.HandleAsync(command, cancellationToken));
}
