using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Board;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(ApiRoutes.Board)]
public sealed class BoardController(TimeProvider time) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<BoardResponse>> Get(
        DateTimeOffset? from, DateTimeOffset? to, IHandler<GetBoardQuery, BoardResponse> handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(GetBoardQuery.For(from, to, time.GetUtcNow()), cancellationToken);
        return result.ToAnswer();
    }
}
