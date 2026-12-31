using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

[ApiController]
[Route(Routes.Calls)]
public sealed class CallsController : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<CallResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CallResponse>> Create(
        CreateCallCommand command,
        [FromServices] UseCase<CreateCallCommand, CallResponse> useCase,
        CancellationToken cancellationToken) =>
        (await useCase.RunAsync(command, cancellationToken)).ToAnswer(StatusCodes.Status201Created);

    [HttpGet(Routes.Suggestion)]
    public async Task<ActionResult<SuggestionResponse>> Suggest(
        Guid id,
        [FromServices] UseCase<GetSuggestionQuery, SuggestionResponse> useCase,
        CancellationToken cancellationToken) =>
        (await useCase.RunAsync(new GetSuggestionQuery(id), cancellationToken)).ToAnswer();

    [HttpPut(Routes.Plan)]
    public async Task<ActionResult<CallResponse>> Plan(
        Guid id,
        PlanCallRequest request,
        [FromServices] UseCase<PlanCallCommand, CallResponse> useCase,
        CancellationToken cancellationToken)
    {
        var command = new PlanCallCommand(id, request.Berth, request.Arrival, request.ExpectedRevision);
        return (await useCase.RunAsync(command, cancellationToken)).ToAnswer();
    }

    [HttpPost(Routes.Cancel)]
    public async Task<ActionResult<CallResponse>> Cancel(
        Guid id,
        CancelCallRequest request,
        [FromServices] UseCase<CancelCallCommand, CallResponse> useCase,
        CancellationToken cancellationToken) =>
        (await useCase.RunAsync(new CancelCallCommand(id, request.ExpectedRevision), cancellationToken)).ToAnswer();

    [HttpGet(Routes.History)]
    public async Task<ActionResult<IReadOnlyList<EventResponse>>> History(
        Guid id,
        [FromServices] UseCase<GetHistoryQuery, IReadOnlyList<EventResponse>> useCase,
        CancellationToken cancellationToken) =>
        (await useCase.RunAsync(new GetHistoryQuery(id), cancellationToken)).ToAnswer();
}
