using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Board;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[Route(Routes.Board)]
public sealed class BoardController(IHandler<GetBoardQuery, BoardResponse> handler) : HarbourController
{
    [HttpGet]
    public Task<ActionResult<BoardResponse>> GetAsync(
        [FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to, CancellationToken cancellationToken) =>
        SendAsync(handler, new GetBoardQuery(from, to), cancellationToken);
}
