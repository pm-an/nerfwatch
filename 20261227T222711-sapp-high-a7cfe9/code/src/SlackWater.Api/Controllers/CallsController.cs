using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Calls;

namespace SlackWater.Api.Controllers;

public sealed record PlanCallRequest(string Berth, DateTimeOffset Arrival, int ExpectedRevision);

public sealed record CancelCallRequest(int ExpectedRevision);

[Route(Routes.Calls)]
public sealed class CallsController : HarbourController
{
    [HttpPost]
    public async Task<IActionResult> Create(
        CreateCallCommand command, [FromServices] CreateCallHandler handler, CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(command, cancellationToken), StatusCodes.Status201Created);

    [HttpGet(Routes.Suggestion)]
    public async Task<IActionResult> Suggestion(
        Guid id, [FromServices] GetSuggestionHandler handler, CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new GetSuggestionQuery(id), cancellationToken));

    [HttpPut(Routes.Plan)]
    public async Task<IActionResult> Plan(
        Guid id, PlanCallRequest request, [FromServices] PlanCallHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var command = new PlanCallCommand(id, request.Berth, request.Arrival, request.ExpectedRevision);
        return Respond(await handler.HandleAsync(command, cancellationToken));
    }

    [HttpPost(Routes.Cancel)]
    public async Task<IActionResult> Cancel(
        Guid id, CancelCallRequest request, [FromServices] CancelCallHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Respond(await handler.HandleAsync(new CancelCallCommand(id, request.ExpectedRevision), cancellationToken));
    }

    [HttpGet(Routes.History)]
    public async Task<IActionResult> History(
        Guid id, [FromServices] GetCallHistoryHandler handler, CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new GetCallHistoryQuery(id), cancellationToken));
}
