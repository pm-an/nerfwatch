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
    [ProducesResponseType<CallResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CallResponse>> Create(
        CreateCallCommand command, [FromServices] CreateCallHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(command, cancellationToken)).ToAnswer(this, StatusCodes.Status201Created);

    [HttpGet(Routes.Suggestion)]
    public async Task<ActionResult<SuggestionResponse>> GetSuggestion(
        Guid id, [FromServices] GetSuggestionHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetSuggestionQuery(id), cancellationToken)).ToAnswer(this);

    [HttpPut(Routes.Plan)]
    public async Task<ActionResult<CallResponse>> Plan(
        Guid id, PlanCallRequest request, [FromServices] PlanCallHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new PlanCallCommand(id, request.Berth, request.Arrival, request.ExpectedRevision), cancellationToken)).ToAnswer(this);

    [HttpPost(Routes.Cancel)]
    public async Task<ActionResult<CallResponse>> Cancel(
        Guid id, CancelCallRequest request, [FromServices] CancelCallHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new CancelCallCommand(id, request.ExpectedRevision), cancellationToken)).ToAnswer(this);

    [HttpGet(Routes.History)]
    public async Task<ActionResult<IReadOnlyList<EventResponse>>> GetHistory(
        Guid id, [FromServices] GetHistoryHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetHistoryQuery(id), cancellationToken)).ToAnswer(this);
}
