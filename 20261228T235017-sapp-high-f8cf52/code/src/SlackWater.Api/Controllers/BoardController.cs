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
        [FromQuery] string? from,
        [FromQuery] string? to,
        [FromServices] GetBoardHandler handler,
        CancellationToken cancellationToken)
    {
        var query = new GetBoardQuery(TimestampConverter.Parse(from), TimestampConverter.Parse(to));
        return this.Answer(await handler.HandleAsync(query, cancellationToken));
    }
}
