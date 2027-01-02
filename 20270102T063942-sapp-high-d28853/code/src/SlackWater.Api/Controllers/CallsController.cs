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
        this.AnswerCreated(await handler.HandleAsync(command, cancellationToken));

    [HttpGet(Routes.Suggestion)]
    [ProducesResponseType<SuggestionResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SuggestionResponse>> Suggest(
        Guid id, [FromServices] GetSuggestionHandler handler, CancellationToken cancellationToken) =>
        this.Answer(await handler.HandleAsync(new GetSuggestionQuery(id), cancellationToken));

    [HttpPut(Routes.Plan)]
    [ProducesResponseType<CallResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CallResponse>> Plan(
        Guid id, PlanCallRequest request, [FromServices] PlanCallHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var command = new PlanCallCommand(id, request.Berth, request.Arrival, request.ExpectedRevision);
        return this.Answer(await handler.HandleAsync(command, cancellationToken));
    }

    [HttpPost(Routes.Cancel)]
    [ProducesResponseType<CallResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CallResponse>> Cancel(
        Guid id, CancelCallRequest request, [FromServices] CancelCallHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return this.Answer(await handler.HandleAsync(new CancelCallCommand(id, request.ExpectedRevision), cancellationToken));
    }

    [HttpGet(Routes.History)]
    [ProducesResponseType<IReadOnlyList<EventResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EventResponse>>> History(
        Guid id, [FromServices] GetHistoryHandler handler, CancellationToken cancellationToken) =>
        this.Answer(await handler.HandleAsync(new GetHistoryQuery(id), cancellationToken));
}
