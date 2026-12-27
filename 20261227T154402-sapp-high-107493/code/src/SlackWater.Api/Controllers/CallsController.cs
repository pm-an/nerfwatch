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
    public async Task<ActionResult<CallResponse>> Create(
        CreateCallCommand command,
        [FromServices] CreateCallHandler handler,
        CancellationToken cancellationToken) =>
        this.ToResponse(await handler.HandleAsync(command, cancellationToken), StatusCodes.Status201Created);

    [HttpGet(Routes.Suggestion)]
    public async Task<ActionResult<SuggestionResponse>> Suggest(
        Guid id,
        [FromServices] GetSuggestionHandler handler,
        CancellationToken cancellationToken) =>
        this.ToResponse(await handler.HandleAsync(new GetSuggestionQuery(id), cancellationToken));

    [HttpPut(Routes.Plan)]
    public async Task<ActionResult<CallResponse>> Plan(
        Guid id,
        PlanCallRequest request,
        [FromServices] PlanCallHandler handler,
        CancellationToken cancellationToken) =>
        this.ToResponse(await handler.HandleAsync(
            new PlanCallCommand(id, request.Berth, request.Arrival, request.ExpectedRevision), cancellationToken));

    [HttpPost(Routes.Cancel)]
    public async Task<ActionResult<CallResponse>> Cancel(
        Guid id,
        CancelCallRequest request,
        [FromServices] CancelCallHandler handler,
        CancellationToken cancellationToken) =>
        this.ToResponse(await handler.HandleAsync(
            new CancelCallCommand(id, request.ExpectedRevision), cancellationToken));

    [HttpGet(Routes.History)]
    public async Task<ActionResult<IReadOnlyList<EventResponse>>> History(
        Guid id,
        [FromServices] GetHistoryHandler handler,
        CancellationToken cancellationToken) =>
        this.ToResponse(await handler.HandleAsync(new GetHistoryQuery(id), cancellationToken));
}
