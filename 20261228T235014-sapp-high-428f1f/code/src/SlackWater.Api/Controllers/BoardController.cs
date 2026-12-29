using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Board;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[Route(Routes.Board)]
public sealed class BoardController : ApiController
{
    [HttpGet]
    public async Task<ActionResult<BoardResponse>> Get(
        DateTimeOffset? from,
        DateTimeOffset? to,
        [FromServices] UseCase<GetBoardQuery, BoardResponse> useCase,
        CancellationToken cancellationToken) =>
        Answer(await useCase.RunAsync(new GetBoardQuery(from, to), cancellationToken));
}
