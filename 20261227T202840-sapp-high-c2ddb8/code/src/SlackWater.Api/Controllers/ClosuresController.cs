using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Closures;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Closures)]
public sealed class ClosuresController : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<AddClosureResponse>> Add(
        AddClosureCommand command,
        [FromServices] IUseCase<AddClosureCommand, AddClosureResponse> useCase,
        CancellationToken cancellationToken) =>
        this.ToResponse(await useCase.HandleAsync(command, cancellationToken), StatusCodes.Status201Created);
}
