using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Board;

namespace SlackWater.Api.Controllers;

[Route(Routes.Board)]
public sealed class BoardController : HarbourController
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromServices] GetBoardHandler handler,
        CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new GetBoardQuery(from, to), cancellationToken));
}
