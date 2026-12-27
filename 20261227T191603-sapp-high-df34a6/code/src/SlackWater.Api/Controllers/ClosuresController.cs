using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Closures;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Closures)]
public sealed class ClosuresController(AddClosureHandler addClosure) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<AddClosureResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AddClosureResponse>> Add(AddClosureCommand command, CancellationToken cancellationToken) =>
        (await addClosure.HandleAsync(command, cancellationToken)).ToActionResult(this, StatusCodes.Status201Created);
}
