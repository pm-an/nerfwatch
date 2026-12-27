using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Calls;

namespace SlackWater.Api.Controllers;

public sealed record PlanCallRequest(string Berth, DateTimeOffset Arrival, int ExpectedRevision);

public sealed record CancelCallRequest(int ExpectedRevision);

[ApiController]
[Route(Routes.Calls)]
public sealed class CallsController : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult> Create(
        CreateCallCommand command, [FromServices] CreateCallHandler handler, CancellationToken cancellationToken) =>
        this.Answer(await handler.HandleAsync(command, cancellationToken), StatusCodes.Status201Created);

    [HttpGet(Routes.Suggestion)]
    public async Task<ActionResult> Suggestion(
        Guid id, [FromServices] GetSuggestionHandler handler, CancellationToken cancellationToken) =>
        this.Answer(await handler.HandleAsync(new(id), cancellationToken));

    [HttpPut(Routes.Plan)]
    public async Task<ActionResult> Plan(
        Guid id, PlanCallRequest request, [FromServices] PlanCallHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var command = new PlanCallCommand(id, request.Berth, request.Arrival, request.ExpectedRevision);
        return this.Answer(await handler.HandleAsync(command, cancellationToken));
    }

    [HttpPost(Routes.Cancel)]
    public async Task<ActionResult> Cancel(
        Guid id, CancelCallRequest request, [FromServices] CancelCallHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return this.Answer(await handler.HandleAsync(new(id, request.ExpectedRevision), cancellationToken));
    }

    [HttpGet(Routes.History)]
    public async Task<ActionResult> History(
        Guid id, [FromServices] GetHistoryHandler handler, CancellationToken cancellationToken) =>
        this.Answer(await handler.HandleAsync(new(id), cancellationToken));
}
