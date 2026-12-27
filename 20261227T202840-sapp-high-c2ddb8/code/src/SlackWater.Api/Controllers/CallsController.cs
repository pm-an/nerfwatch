using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;
using SlackWater.Application.Planning;

namespace SlackWater.Api.Controllers;

public sealed record PlanCallRequest(string Berth, DateTimeOffset Arrival, int ExpectedRevision);

public sealed record CancelCallRequest(int ExpectedRevision);

[ApiController]
[Route(Routes.Calls)]
public sealed class CallsController : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<ActionResult<CallResponse>> Create(
        CreateCallCommand command,
        [FromServices] IUseCase<CreateCallCommand, CallResponse> useCase,
        CancellationToken cancellationToken) =>
        this.ToResponse(await useCase.HandleAsync(command, cancellationToken), StatusCodes.Status201Created);

    [HttpGet(Routes.CallSuggestion)]
    public async Task<ActionResult<SuggestionResponse>> Suggest(
        Guid id,
        [FromServices] IUseCase<SuggestSlotQuery, SuggestionResponse> useCase,
        CancellationToken cancellationToken) =>
        this.ToResponse(await useCase.HandleAsync(new SuggestSlotQuery(id), cancellationToken));

    [HttpPut(Routes.CallPlan)]
    public async Task<ActionResult<CallResponse>> Plan(
        Guid id,
        PlanCallRequest request,
        [FromServices] IUseCase<PlanCallCommand, CallResponse> useCase,
        CancellationToken cancellationToken) =>
        this.ToResponse(await useCase.HandleAsync(
            new PlanCallCommand(id, request.Berth, request.Arrival, request.ExpectedRevision), cancellationToken));

    [HttpPost(Routes.CallCancel)]
    public async Task<ActionResult<CallResponse>> Cancel(
        Guid id,
        CancelCallRequest request,
        [FromServices] IUseCase<CancelCallCommand, CallResponse> useCase,
        CancellationToken cancellationToken) =>
        this.ToResponse(await useCase.HandleAsync(new CancelCallCommand(id, request.ExpectedRevision), cancellationToken));

    [HttpGet(Routes.CallHistory)]
    public async Task<ActionResult<IReadOnlyList<EventResponse>>> History(
        Guid id,
        [FromServices] IUseCase<GetCallHistoryQuery, IReadOnlyList<EventResponse>> useCase,
        CancellationToken cancellationToken) =>
        this.ToResponse(await useCase.HandleAsync(new GetCallHistoryQuery(id), cancellationToken));
}
