using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Board;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Board)]
public sealed class BoardController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<BoardResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(
        [FromQuery] DateTimeOffset from,
        [FromQuery] DateTimeOffset to,
        [FromServices] IRequestHandler<GetBoardQuery, BoardResponse> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetBoardQuery(from, to), cancellationToken)).ToAnswer();
}
