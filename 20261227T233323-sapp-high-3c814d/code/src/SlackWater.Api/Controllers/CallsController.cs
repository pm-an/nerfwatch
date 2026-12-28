using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Calls;

namespace SlackWater.Api.Controllers;

public sealed record PlanCallRequest(string? Berth, DateTimeOffset? Arrival, int? ExpectedRevision);

public sealed record CancelCallRequest(int? ExpectedRevision);

[Route(ApiRoutes.Calls)]
public sealed class CallsController : HarbourController
{
    [HttpPost]
    public async Task<IActionResult> Create(
        CreateCallCommand command, [FromServices] CreateCallHandler handler, CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(command, cancellationToken), StatusCodes.Status201Created);

    [HttpGet(ApiRoutes.Suggestion)]
    public async Task<IActionResult> Suggestion(
        Guid id, [FromServices] GetSuggestionHandler handler, CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new GetSuggestionQuery(id), cancellationToken));

    [HttpPut(ApiRoutes.Plan)]
    public async Task<IActionResult> Plan(
        Guid id, PlanCallRequest request, [FromServices] PlanCallHandler handler, CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(
            new PlanCallCommand(id, request.Berth, request.Arrival, request.ExpectedRevision), cancellationToken));

    [HttpPost(ApiRoutes.Cancel)]
    public async Task<IActionResult> Cancel(
        Guid id, CancelCallRequest request, [FromServices] CancelCallHandler handler, CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new CancelCallCommand(id, request.ExpectedRevision), cancellationToken));

    [HttpGet(ApiRoutes.History)]
    public async Task<IActionResult> History(
        Guid id, [FromServices] GetHistoryHandler handler, CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new GetHistoryQuery(id), cancellationToken));
}
