using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Calls;
using SlackWater.Application.Calls.CancelCall;
using SlackWater.Application.Calls.CreateCall;
using SlackWater.Application.Calls.GetHistory;
using SlackWater.Application.Calls.PlanCall;
using SlackWater.Application.Calls.SuggestSlot;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

public sealed record PlanCallRequest(string Berth, DateTimeOffset Arrival, int ExpectedRevision);

public sealed record CancelCallRequest(int ExpectedRevision);

[Route(Routes.Calls)]
public sealed class CallsController : HarbourController
{
    [HttpPost]
    [ProducesResponseType<CallResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CallResponse>> Create(
        CreateCallCommand command,
        [FromServices] IHandler<CreateCallCommand, CallResponse> handler,
        CancellationToken cancellationToken) =>
        Answer(await handler.HandleAsync(command, cancellationToken), StatusCodes.Status201Created);

    [HttpGet(Routes.Suggestion)]
    public async Task<ActionResult<SuggestionResponse>> Suggest(
        Guid id,
        [FromServices] IHandler<SuggestSlotQuery, SuggestionResponse> handler,
        CancellationToken cancellationToken) =>
        Answer(await handler.HandleAsync(new SuggestSlotQuery(id), cancellationToken));

    [HttpPut(Routes.Plan)]
    public async Task<ActionResult<CallResponse>> Plan(
        Guid id,
        PlanCallRequest request,
        [FromServices] IHandler<PlanCallCommand, CallResponse> handler,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var command = new PlanCallCommand(id, request.Berth, request.Arrival, request.ExpectedRevision);
        return Answer(await handler.HandleAsync(command, cancellationToken));
    }

    [HttpPost(Routes.Cancel)]
    public async Task<ActionResult<CallResponse>> Cancel(
        Guid id,
        CancelCallRequest request,
        [FromServices] IHandler<CancelCallCommand, CallResponse> handler,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Answer(await handler.HandleAsync(new CancelCallCommand(id, request.ExpectedRevision), cancellationToken));
    }

    [HttpGet(Routes.History)]
    public async Task<ActionResult<IReadOnlyList<EventResponse>>> History(
        Guid id,
        [FromServices] IHandler<GetHistoryQuery, IReadOnlyList<EventResponse>> handler,
        CancellationToken cancellationToken) =>
        Answer(await handler.HandleAsync(new GetHistoryQuery(id), cancellationToken));
}
