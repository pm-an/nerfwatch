using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Closures;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Closures)]
public sealed class ClosuresController : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<AddClosureResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AddClosureResponse>> AddAsync(
        AddClosureCommand command, [FromServices] AddClosureHandler handler, CancellationToken cancellationToken) =>
        this.ToResult(
            await handler.HandleAsync(command, cancellationToken),
            added => StatusCode(StatusCodes.Status201Created, added));
}
