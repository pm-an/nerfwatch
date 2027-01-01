using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Closures;

namespace SlackWater.Api.Controllers;

[Route(Routes.Closures)]
public sealed class ClosuresController : HarbourController
{
    [HttpPost]
    public async Task<ActionResult<AddClosureResponse>> Add(
        AddClosureCommand command, [FromServices] AddClosureHandler handler, CancellationToken cancellationToken) =>
        Answer(await handler.HandleAsync(command, cancellationToken), StatusCodes.Status201Created);
}
