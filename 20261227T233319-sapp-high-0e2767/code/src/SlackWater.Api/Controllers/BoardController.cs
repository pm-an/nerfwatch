using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Board;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[Route(Routes.Board)]
public sealed class BoardController : HarbourController
{
    [HttpGet]
    public async Task<ActionResult<BoardResponse>> Get(
        [FromQuery] DateTimeOffset from,
        [FromQuery] DateTimeOffset to,
        [FromServices] IRequestHandler<GetBoardQuery, BoardResponse> handler,
        CancellationToken cancellationToken) =>
        Answer(await handler.HandleAsync(new GetBoardQuery(from.ToUniversalTime(), to.ToUniversalTime()), cancellationToken));
}
