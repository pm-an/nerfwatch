using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[Route(Routes.Closures)]
public sealed class ClosuresController(IHandler<AddClosureCommand, AddClosureResponse> handler) : HarbourController
{
    [HttpPost]
    [ProducesResponseType<AddClosureResponse>(StatusCodes.Status201Created)]
    public Task<ActionResult<AddClosureResponse>> AddAsync(AddClosureCommand command, CancellationToken cancellationToken) =>
        SendAsync(handler, command, cancellationToken, StatusCodes.Status201Created);
}
