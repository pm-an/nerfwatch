using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

internal static class ResultExtensions
{
    public static ActionResult<T> ToAnswer<T>(this Result<T> result, ControllerBase controller, int successStatus = StatusCodes.Status200OK) =>
        result.Match<ActionResult<T>>(
            value => controller.StatusCode(successStatus, value),
            failure => ProblemAnswers.From(controller, failure));
}
