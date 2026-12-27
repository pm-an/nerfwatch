using System.ComponentModel.DataAnnotations;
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
        [Required] UtcTime? from,
        [Required] UtcTime? to,
        [FromServices] GetBoardHandler handler,
        CancellationToken cancellationToken) =>
        this.ToResponse(await handler.HandleAsync(
            new GetBoardQuery(from!.Value.Value, to!.Value.Value), cancellationToken));
}
