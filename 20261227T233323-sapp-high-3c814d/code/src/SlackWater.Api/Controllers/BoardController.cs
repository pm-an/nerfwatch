using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Board;

namespace SlackWater.Api.Controllers;

[Route(ApiRoutes.Board)]
public sealed class BoardController : HarbourController
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] string? from,
        [FromQuery] string? to,
        [FromServices] GetBoardHandler handler,
        CancellationToken cancellationToken)
    {
        var query = new GetBoardQuery(Time(from, nameof(from)), Time(to, nameof(to)));
        return ModelState.IsValid
            ? Respond(await handler.HandleAsync(query, cancellationToken))
            : ValidationProblem(ModelState);
    }

    private DateTimeOffset? Time(string? text, string name)
    {
        if (text is null)
        {
            return null;
        }

        if (Iso8601.TryParse(text, out var moment))
        {
            return moment;
        }

        ModelState.AddModelError(name, Iso8601.NotATime);
        return null;
    }
}
