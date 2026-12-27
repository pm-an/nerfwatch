using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Closures;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Closures)]
public sealed class ClosuresController : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult> AddAsync(
        AddClosureCommand command,
        [FromServices] AddClosureHandler handler,
        CancellationToken cancellationToken) =>
        this.Answer(await handler.HandleAsync(command, cancellationToken), StatusCodes.Status201Created);
}
