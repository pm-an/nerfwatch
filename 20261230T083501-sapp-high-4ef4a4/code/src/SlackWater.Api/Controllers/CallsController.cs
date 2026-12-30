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
    public async Task<ActionResult<CallResponse>> Create(
        CreateCallCommand command,
        [FromServices] IHandler<CreateCallCommand, CallResponse> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(command, cancellationToken)).ToAnswer(this, StatusCodes.Status201Created);

    [HttpGet(Routes.Suggestion)]
    public async Task<ActionResult<SuggestionResponse>> Suggest(
        Guid id,
        [FromServices] IHandler<GetSuggestionQuery, SuggestionResponse> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetSuggestionQuery(id), cancellationToken)).ToAnswer(this);

    [HttpPut(Routes.Plan)]
    public async Task<ActionResult<CallResponse>> Plan(
        Guid id,
        PlanCallRequest request,
        [FromServices] IHandler<PlanCallCommand, CallResponse> handler,
        CancellationToken cancellationToken)
    {
        var command = new PlanCallCommand(id, request.Berth, request.Arrival, request.ExpectedRevision);
        return (await handler.HandleAsync(command, cancellationToken)).ToAnswer(this);
    }

    [HttpPost(Routes.Cancel)]
    public async Task<ActionResult<CallResponse>> Cancel(
        Guid id,
        CancelCallRequest request,
        [FromServices] IHandler<CancelCallCommand, CallResponse> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new CancelCallCommand(id, request.ExpectedRevision), cancellationToken)).ToAnswer(this);

    [HttpGet(Routes.History)]
    public async Task<ActionResult<IReadOnlyList<EventResponse>>> History(
        Guid id,
        [FromServices] IHandler<GetHistoryQuery, IReadOnlyList<EventResponse>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetHistoryQuery(id), cancellationToken)).ToAnswer(this);
}
