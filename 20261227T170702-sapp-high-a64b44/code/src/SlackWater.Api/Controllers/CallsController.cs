using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

public sealed record PlanCallRequest(string Berth, DateTimeOffset Arrival, int ExpectedRevision);

public sealed record CancelCallRequest(int ExpectedRevision);

[Route(Routes.Calls)]
public sealed class CallsController : HarbourController
{
    [HttpPost]
    [ProducesResponseType<CallResponse>(StatusCodes.Status201Created)]
    public Task<ActionResult<CallResponse>> CreateAsync(
        CreateCallCommand command,
        [FromServices] IHandler<CreateCallCommand, CallResponse> handler,
        CancellationToken cancellationToken) =>
        SendAsync(handler, command, cancellationToken, StatusCodes.Status201Created);

    [HttpGet(Routes.Suggestion)]
    public Task<ActionResult<SuggestionResponse>> SuggestAsync(
        Guid id, [FromServices] IHandler<GetSuggestionQuery, SuggestionResponse> handler, CancellationToken cancellationToken) =>
        SendAsync(handler, new GetSuggestionQuery(id), cancellationToken);

    [HttpPut(Routes.Plan)]
    public Task<ActionResult<CallResponse>> PlanAsync(
        Guid id,
        PlanCallRequest request,
        [FromServices] IHandler<PlanCallCommand, CallResponse> handler,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return SendAsync(
            handler, new PlanCallCommand(id, request.Berth, request.Arrival, request.ExpectedRevision), cancellationToken);
    }

    [HttpPost(Routes.Cancel)]
    public Task<ActionResult<CallResponse>> CancelAsync(
        Guid id,
        CancelCallRequest request,
        [FromServices] IHandler<CancelCallCommand, CallResponse> handler,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return SendAsync(handler, new CancelCallCommand(id, request.ExpectedRevision), cancellationToken);
    }

    [HttpGet(Routes.History)]
    public Task<ActionResult<EventResponse[]>> HistoryAsync(
        Guid id, [FromServices] IHandler<GetHistoryQuery, EventResponse[]> handler, CancellationToken cancellationToken) =>
        SendAsync(handler, new GetHistoryQuery(id), cancellationToken);
}
