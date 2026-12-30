using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Board;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Board)]
public sealed class BoardController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<BoardResponse>> Get(
        [FromQuery, ModelBinder<IsoTimeModelBinder>] DateTimeOffset from,
        [FromQuery, ModelBinder<IsoTimeModelBinder>] DateTimeOffset to,
        [FromServices] IHandler<GetBoardQuery, BoardResponse> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetBoardQuery(from, to), cancellationToken)).ToAnswer(this);
}
