using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Board;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Board)]
public sealed class BoardController(GetBoardHandler getBoard) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<BoardResponse>> Get(
        [FromQuery] DateTimeOffset from,
        [FromQuery] DateTimeOffset to,
        CancellationToken cancellationToken) =>
        (await getBoard.HandleAsync(new GetBoardQuery(from, to), cancellationToken)).ToActionResult(this);
}
