using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Closures)]
public sealed class ClosuresController : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<AddClosureResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AddClosureResponse>> Add(
        AddClosureCommand command,
        [FromServices] IHandler<AddClosureCommand, AddClosureResponse> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(command, cancellationToken)).ToAnswer(this, StatusCodes.Status201Created);
}
