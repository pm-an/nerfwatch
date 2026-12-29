using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[Route(Routes.Calls)]
public sealed class CallsController : ApiController
{
    [HttpPost]
    [ProducesResponseType<CallResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CallResponse>> CreateAsync(
        CreateCallCommand command,
        [FromServices] IHandler<CreateCallCommand, CallResponse> handler,
        CancellationToken cancellationToken) =>
        Answer(await handler.HandleAsync(command, cancellationToken), StatusCodes.Status201Created);

    [HttpGet(Routes.Suggestion)]
    public async Task<ActionResult<SuggestionResponse>> GetSuggestionAsync(
        Guid id,
        [FromServices] IHandler<GetSuggestionQuery, SuggestionResponse> handler,
        CancellationToken cancellationToken) =>
        Answer(await handler.HandleAsync(new GetSuggestionQuery(id), cancellationToken));

    [HttpPut(Routes.Plan)]
    public async Task<ActionResult<CallResponse>> PlanAsync(
        Guid id,
        PlanCallRequest request,
        [FromServices] IHandler<PlanCallCommand, CallResponse> handler,
        CancellationToken cancellationToken) =>
        Answer(await handler.HandleAsync(
            new PlanCallCommand(id, request.Berth, request.Arrival, request.ExpectedRevision),
            cancellationToken));

    [HttpPost(Routes.Cancel)]
    public async Task<ActionResult<CallResponse>> CancelAsync(
        Guid id,
        CancelCallRequest request,
        [FromServices] IHandler<CancelCallCommand, CallResponse> handler,
        CancellationToken cancellationToken) =>
        Answer(await handler.HandleAsync(new CancelCallCommand(id, request.ExpectedRevision), cancellationToken));

    [HttpGet(Routes.History)]
    public async Task<ActionResult<IReadOnlyList<EventResponse>>> GetHistoryAsync(
        Guid id,
        [FromServices] IHandler<GetHistoryQuery, IReadOnlyList<EventResponse>> handler,
        CancellationToken cancellationToken) =>
        Answer(await handler.HandleAsync(new GetHistoryQuery(id), cancellationToken));
}
