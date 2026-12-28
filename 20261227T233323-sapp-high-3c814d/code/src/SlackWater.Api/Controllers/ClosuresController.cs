using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Closures;

namespace SlackWater.Api.Controllers;

[Route(ApiRoutes.Closures)]
public sealed class ClosuresController : HarbourController
{
    [HttpPost]
    public async Task<IActionResult> Add(
        AddClosureCommand command, [FromServices] AddClosureHandler handler, CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(command, cancellationToken), StatusCodes.Status201Created);
}
