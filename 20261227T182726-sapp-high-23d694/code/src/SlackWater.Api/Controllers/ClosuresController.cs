using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Closures;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(ApiRoutes.Closures)]
public sealed class ClosuresController : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<AddClosureResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AddClosureResponse>> Add(
        AddClosureCommand command, IHandler<AddClosureCommand, AddClosureResponse> handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return result.ToAnswer(StatusCodes.Status201Created);
    }
}
