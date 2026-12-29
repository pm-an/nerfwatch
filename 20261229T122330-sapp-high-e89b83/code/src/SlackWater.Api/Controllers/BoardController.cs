using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Board;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[Route(Routes.Board)]
public sealed class BoardController(IHandler<GetBoardQuery, BoardResponse> getBoard) : ApiController
{
    [HttpGet]
    public async Task<ActionResult<BoardResponse>> GetAsync(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken) =>
        Answer(await getBoard.HandleAsync(new GetBoardQuery(from, to), cancellationToken));
}
