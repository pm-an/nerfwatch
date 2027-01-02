using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Board;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Board)]
public sealed class BoardController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<BoardResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BoardResponse>> Get(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromServices] GetBoardHandler handler,
        CancellationToken cancellationToken) =>
        this.Answer(await handler.HandleAsync(new GetBoardQuery(from, to), cancellationToken));
}
