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
    public async Task<ActionResult<CallResponse>> CreateAsync(
        CreateCallCommand command, [FromServices] CreateCallHandler handler, CancellationToken cancellationToken) =>
        this.ToResult(
            await handler.HandleAsync(command, cancellationToken),
            call => StatusCode(StatusCodes.Status201Created, call));

    [HttpGet(Routes.Suggestion)]
    public async Task<ActionResult<SuggestionResponse>> SuggestAsync(
        Guid id, [FromServices] GetSuggestionHandler handler, CancellationToken cancellationToken) =>
        this.ToResult(await handler.HandleAsync(id, cancellationToken));

    [HttpPut(Routes.Plan)]
    public async Task<ActionResult<CallResponse>> PlanAsync(
        Guid id, PlanCallRequest request, [FromServices] PlanCallHandler handler, CancellationToken cancellationToken) =>
        this.ToResult(await handler.HandleAsync(
            new PlanCallCommand(id, request.Berth, request.Arrival, request.ExpectedRevision), cancellationToken));

    [HttpPost(Routes.Cancel)]
    public async Task<ActionResult<CallResponse>> CancelAsync(
        Guid id, CancelCallRequest request, [FromServices] CancelCallHandler handler, CancellationToken cancellationToken) =>
        this.ToResult(await handler.HandleAsync(new CancelCallCommand(id, request.ExpectedRevision), cancellationToken));

    [HttpGet(Routes.History)]
    public async Task<ActionResult<IReadOnlyList<EventResponse>>> GetHistoryAsync(
        Guid id, [FromServices] GetHistoryHandler handler, CancellationToken cancellationToken) =>
        this.ToResult(await handler.HandleAsync(id, cancellationToken));
}
