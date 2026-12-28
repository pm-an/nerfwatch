using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[Route(Routes.Closures)]
public sealed class ClosuresController : HarbourController
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<AddClosureResponse>> Add(
        AddClosureCommand command,
        [FromServices] IRequestHandler<AddClosureCommand, AddClosureResponse> handler,
        CancellationToken cancellationToken) =>
        Answer(await handler.HandleAsync(command, cancellationToken), StatusCodes.Status201Created);
}
