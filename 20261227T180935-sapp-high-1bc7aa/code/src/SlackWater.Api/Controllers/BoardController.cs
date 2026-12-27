using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Board;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Board)]
public sealed class BoardController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<BoardResponse>> Get(
        DateTimeOffset from, DateTimeOffset to, [FromServices] GetBoardHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetBoardQuery(from.ToUniversalTime(), to.ToUniversalTime()), cancellationToken)).ToAnswer(this);
}
