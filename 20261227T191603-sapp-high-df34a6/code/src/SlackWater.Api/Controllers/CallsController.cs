using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Calls;
using SlackWater.Application.Harbours;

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
        [FromServices] CreateCallHandler handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(command, cancellationToken)).ToActionResult(this, StatusCodes.Status201Created);

    [HttpGet(Routes.CallSuggestion)]
    public async Task<ActionResult<SuggestionResponse>> Suggest(
        Guid id,
        [FromServices] SuggestSlotHandler handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new SuggestSlotQuery(id), cancellationToken)).ToActionResult(this);

    [HttpPut(Routes.CallPlan)]
    public async Task<ActionResult<CallResponse>> Plan(
        Guid id,
        PlanCallRequest request,
        [FromServices] PlanCallHandler handler,
        CancellationToken cancellationToken)
    {
        var stay = new DayPlanStay(id, request.Berth, request.Arrival, request.ExpectedRevision);
        return (await handler.HandleAsync(new PlanCallCommand(stay), cancellationToken)).ToActionResult(this);
    }

    [HttpPost(Routes.CallCancel)]
    public async Task<ActionResult<CallResponse>> Cancel(
        Guid id,
        CancelCallRequest request,
        [FromServices] CancelCallHandler handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new CancelCallCommand(id, request.ExpectedRevision), cancellationToken)).ToActionResult(this);

    [HttpGet(Routes.CallHistory)]
    public async Task<ActionResult<IReadOnlyList<EventResponse>>> History(
        Guid id,
        [FromServices] GetCallHistoryHandler handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetCallHistoryQuery(id), cancellationToken)).ToActionResult(this);
}
