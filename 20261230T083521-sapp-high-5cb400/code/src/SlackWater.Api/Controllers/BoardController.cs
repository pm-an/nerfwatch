using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Board;

namespace SlackWater.Api.Controllers;

[Route(Routes.Board)]
public sealed class BoardController : ApiController
{
    [HttpGet]
    public async Task<ActionResult<BoardResponse>> Get(
        [FromQuery] string? from, [FromQuery] string? to, [FromServices] GetBoardHandler handler, CancellationToken cancellationToken) =>
        Answer(await handler.HandleAsync(new GetBoardQuery(IsoTime.Parse(from), IsoTime.Parse(to)), cancellationToken));
}
