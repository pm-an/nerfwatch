using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Board;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Board)]
public sealed class BoardController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult> GetAsync(
        [ModelBinder<UtcTimeBinder>] DateTimeOffset? from,
        [ModelBinder<UtcTimeBinder>] DateTimeOffset? to,
        [FromServices] GetBoardHandler handler,
        CancellationToken cancellationToken) =>
        this.Answer(await handler.HandleAsync(new GetBoardQuery(from, to), cancellationToken));
}
