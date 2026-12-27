using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Abstractions;
using SlackWater.Application.Calls;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(ApiRoutes.Calls)]
public sealed class CallsController : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<CallResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CallResponse>> Create(
        CreateCallCommand command, IHandler<CreateCallCommand, CallResponse> handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return result.ToAnswer(StatusCodes.Status201Created);
    }

    [HttpGet(ApiRoutes.Suggestion)]
    public async Task<ActionResult<SuggestionResponse>> GetSuggestion(
        Guid id, IHandler<GetSuggestionQuery, SuggestionResponse> handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetSuggestionQuery(id), cancellationToken);
        return result.ToAnswer();
    }

    [HttpPut(ApiRoutes.Plan)]
    public async Task<ActionResult<CallResponse>> Plan(
        Guid id, PlanCallRequest request, IHandler<PlanCallCommand, CallResponse> handler, CancellationToken cancellationToken)
    {
        var command = new PlanCallCommand(id, request.Berth, request.Arrival, request.ExpectedRevision);
        var result = await handler.HandleAsync(command, cancellationToken);
        return result.ToAnswer();
    }

    [HttpPost(ApiRoutes.Cancel)]
    public async Task<ActionResult<CallResponse>> Cancel(
        Guid id, CancelCallRequest request, IHandler<CancelCallCommand, CallResponse> handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new CancelCallCommand(id, request.ExpectedRevision), cancellationToken);
        return result.ToAnswer();
    }

    [HttpGet(ApiRoutes.History)]
    public async Task<ActionResult<IReadOnlyList<EventResponse>>> GetHistory(
        Guid id, IHandler<GetHistoryQuery, IReadOnlyList<EventResponse>> handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetHistoryQuery(id), cancellationToken);
        return result.ToAnswer();
    }
}
