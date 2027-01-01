using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Board;

namespace SlackWater.Api.Controllers;

[Route(Routes.Board)]
public sealed class BoardController : HarbourController
{
    [HttpGet]
    public async Task<ActionResult<BoardResponse>> Get(
        DateTimeOffset? from,
        DateTimeOffset? to,
        [FromServices] GetBoardHandler handler,
        CancellationToken cancellationToken) =>
        Answer(await handler.HandleAsync(new GetBoardQuery(from, to), cancellationToken));
}
