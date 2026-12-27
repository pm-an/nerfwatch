using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Closures;

namespace SlackWater.Api.Controllers;

[Route(Routes.Closures)]
public sealed class ClosuresController : HarbourController
{
    [HttpPost]
    public async Task<IActionResult> Add(
        AddClosureCommand command, [FromServices] AddClosureHandler handler, CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(command, cancellationToken), StatusCodes.Status201Created);
}
