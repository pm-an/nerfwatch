using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[Route(Routes.Closures)]
public sealed class ClosuresController(IHandler<AddClosureCommand, AddClosureResponse> addClosure) : ApiController
{
    [HttpPost]
    [ProducesResponseType<AddClosureResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AddClosureResponse>> AddAsync(AddClosureCommand command, CancellationToken cancellationToken) =>
        Answer(await addClosure.HandleAsync(command, cancellationToken), StatusCodes.Status201Created);
}
