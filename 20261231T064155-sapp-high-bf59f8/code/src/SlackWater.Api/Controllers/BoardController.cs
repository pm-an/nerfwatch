using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application;
using SlackWater.Application.Board;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Board)]
public sealed class BoardController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<BoardResponse>> Get(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromServices] GetBoardHandler handler,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await handler.HandleAsync(new GetBoardQuery(from, to), cancellationToken));
}
