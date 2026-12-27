using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Board;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Board)]
public sealed class BoardController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<BoardResponse>> Get(
        [ModelBinder<IsoTimeModelBinder>(Name = "from")] DateTimeOffset from,
        [ModelBinder<IsoTimeModelBinder>(Name = "to")] DateTimeOffset to,
        [FromServices] IUseCase<GetBoardQuery, BoardResponse> useCase,
        CancellationToken cancellationToken) =>
        this.ToResponse(await useCase.HandleAsync(new GetBoardQuery(from, to), cancellationToken));
}
