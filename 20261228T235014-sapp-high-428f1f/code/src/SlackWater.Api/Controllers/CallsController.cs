using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Calls;
using SlackWater.Application.Common;

namespace SlackWater.Api.Controllers;

public sealed record PlanCallRequest(string Berth, DateTimeOffset Arrival, int ExpectedRevision);

public sealed record CancelCallRequest(int ExpectedRevision);

[Route(Routes.Calls)]
public sealed class CallsController : ApiController
{
    [HttpPost]
    [ProducesResponseType<CallResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CallResponse>> Create(
        CreateCallCommand command,
        [FromServices] UseCase<CreateCallCommand, CallResponse> useCase,
        CancellationToken cancellationToken) =>
        Answer(await useCase.RunAsync(command, cancellationToken), StatusCodes.Status201Created);

    [HttpGet(Routes.Suggestion)]
    public async Task<ActionResult<SuggestionResponse>> Suggest(
        Guid id,
        [FromServices] UseCase<SuggestSlotQuery, SuggestionResponse> useCase,
        CancellationToken cancellationToken) =>
        Answer(await useCase.RunAsync(new SuggestSlotQuery(id), cancellationToken));

    [HttpPut(Routes.Plan)]
    public async Task<ActionResult<CallResponse>> Plan(
        Guid id,
        PlanCallRequest request,
        [FromServices] UseCase<PlanCallCommand, CallResponse> useCase,
        CancellationToken cancellationToken)
    {
        var command = new PlanCallCommand(id, request.Berth, request.Arrival, request.ExpectedRevision);
        return Answer(await useCase.RunAsync(command, cancellationToken));
    }

    [HttpPost(Routes.Cancel)]
    public async Task<ActionResult<CallResponse>> Cancel(
        Guid id,
        CancelCallRequest request,
        [FromServices] UseCase<CancelCallCommand, CallResponse> useCase,
        CancellationToken cancellationToken) =>
        Answer(await useCase.RunAsync(new CancelCallCommand(id, request.ExpectedRevision), cancellationToken));

    [HttpGet(Routes.History)]
    public async Task<ActionResult<List<EventResponse>>> History(
        Guid id,
        [FromServices] UseCase<GetHistoryQuery, List<EventResponse>> useCase,
        CancellationToken cancellationToken) =>
        Answer(await useCase.RunAsync(new GetHistoryQuery(id), cancellationToken));
}
