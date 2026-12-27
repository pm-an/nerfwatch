using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Board;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Board)]
public sealed class BoardController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<BoardResponse>> GetAsync(
        [FromQuery] DateTimeOffset from,
        [FromQuery] DateTimeOffset to,
        [FromServices] GetBoardHandler handler,
        CancellationToken cancellationToken) =>
        this.ToResult(await handler.HandleAsync(new GetBoardQuery(from, to), cancellationToken));
}
