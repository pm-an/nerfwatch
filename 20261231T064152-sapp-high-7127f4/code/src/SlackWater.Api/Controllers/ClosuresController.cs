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
    [ProducesResponseType<AddClosureResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AddClosureResponse>> Add(
        AddClosureCommand command,
        [FromServices] UseCase<AddClosureCommand, AddClosureResponse> useCase,
        CancellationToken cancellationToken) =>
        (await useCase.RunAsync(command, cancellationToken)).ToAnswer(StatusCodes.Status201Created);
}
