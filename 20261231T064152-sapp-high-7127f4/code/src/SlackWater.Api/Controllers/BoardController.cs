using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Common;
using SlackWater.Application.Harbours;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Board)]
public sealed class BoardController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<BoardResponse>> Get(
        DateTimeOffset? from,
        DateTimeOffset? to,
        [FromServices] UseCase<GetBoardQuery, BoardResponse> useCase,
        CancellationToken cancellationToken) =>
        (await useCase.RunAsync(new GetBoardQuery(from, to), cancellationToken)).ToAnswer();
}
