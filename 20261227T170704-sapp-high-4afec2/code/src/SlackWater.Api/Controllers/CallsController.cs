using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

public sealed record PlanCallRequest(string Berth, DateTimeOffset Arrival, int ExpectedRevision);

public sealed record CancelCallRequest(int ExpectedRevision);

[ApiController]
[Route(Routes.Calls)]
public sealed class CallsController : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<CallResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(
        CreateCallCommand command,
        [FromServices] IRequestHandler<CreateCallCommand, CallResponse> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(command, cancellationToken)).ToAnswer(StatusCodes.Status201Created);

    [HttpGet(Routes.Suggestion)]
    [ProducesResponseType<SuggestionResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Suggest(
        Guid id,
        [FromServices] IRequestHandler<GetSuggestionQuery, SuggestionResponse> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetSuggestionQuery(id), cancellationToken)).ToAnswer();

    [HttpPut(Routes.Plan)]
    [ProducesResponseType<CallResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Plan(
        Guid id,
        PlanCallRequest request,
        [FromServices] IRequestHandler<PlanCallCommand, CallResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new PlanCallCommand(id, request.Berth, request.Arrival, request.ExpectedRevision);
        return (await handler.HandleAsync(command, cancellationToken)).ToAnswer();
    }

    [HttpPost(Routes.Cancel)]
    [ProducesResponseType<CallResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(
        Guid id,
        CancelCallRequest request,
        [FromServices] IRequestHandler<CancelCallCommand, CallResponse> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new CancelCallCommand(id, request.ExpectedRevision), cancellationToken)).ToAnswer();

    [HttpGet(Routes.History)]
    [ProducesResponseType<IReadOnlyList<EventResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> History(
        Guid id,
        [FromServices] IRequestHandler<GetHistoryQuery, IReadOnlyList<EventResponse>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetHistoryQuery(id), cancellationToken)).ToAnswer();
}
