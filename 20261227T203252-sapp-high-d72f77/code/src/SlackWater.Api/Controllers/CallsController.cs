using Microsoft.AspNetCore.Mvc;
using SlackWater.Api.Http;
using SlackWater.Application.Calls;

namespace SlackWater.Api.Controllers;

public sealed record PlanCallRequest(string Berth, DateTimeOffset Arrival, int ExpectedRevision);

public sealed record CancelCallRequest(int ExpectedRevision);

[ApiController]
[Route(Routes.Calls)]
public sealed class CallsController : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult> CreateAsync(
        CreateCallCommand command,
        [FromServices] CreateCallHandler handler,
        CancellationToken cancellationToken) =>
        this.Answer(await handler.HandleAsync(command, cancellationToken), StatusCodes.Status201Created);

    [HttpGet(Routes.Suggestion)]
    public async Task<ActionResult> SuggestAsync(
        Guid id,
        [FromServices] GetSuggestionHandler handler,
        CancellationToken cancellationToken) =>
        this.Answer(await handler.HandleAsync(new GetSuggestionQuery(id), cancellationToken));

    [HttpPut(Routes.Plan)]
    public async Task<ActionResult> PlanAsync(
        Guid id,
        PlanCallRequest request,
        [FromServices] PlanCallHandler handler,
        CancellationToken cancellationToken) =>
        this.Answer(await handler.HandleAsync(
            new PlanCallCommand(id, request.Berth, request.Arrival, request.ExpectedRevision),
            cancellationToken));

    [HttpPost(Routes.Cancel)]
    public async Task<ActionResult> CancelAsync(
        Guid id,
        CancelCallRequest request,
        [FromServices] CancelCallHandler handler,
        CancellationToken cancellationToken) =>
        this.Answer(await handler.HandleAsync(new CancelCallCommand(id, request.ExpectedRevision), cancellationToken));

    [HttpGet(Routes.History)]
    public async Task<ActionResult> HistoryAsync(
        Guid id,
        [FromServices] GetHistoryHandler handler,
        CancellationToken cancellationToken) =>
        this.Answer(await handler.HandleAsync(new GetHistoryQuery(id), cancellationToken));
}
