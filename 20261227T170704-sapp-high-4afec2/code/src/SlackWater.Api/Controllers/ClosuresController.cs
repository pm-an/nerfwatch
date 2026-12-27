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
    public async Task<IActionResult> Add(
        AddClosureCommand command,
        [FromServices] IRequestHandler<AddClosureCommand, AddClosureResponse> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(command, cancellationToken)).ToAnswer(StatusCodes.Status201Created);
}
