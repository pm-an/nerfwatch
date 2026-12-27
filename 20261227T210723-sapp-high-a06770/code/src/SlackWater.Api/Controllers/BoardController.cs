using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Board;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Board)]
public sealed class BoardController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult> Get(
        [FromQuery] string? from,
        [FromQuery] string? to,
        [FromServices] GetBoardHandler handler,
        CancellationToken cancellationToken) =>
        this.Answer(await handler.HandleAsync(new(IsoTime.Parse(from), IsoTime.Parse(to)), cancellationToken));
}
