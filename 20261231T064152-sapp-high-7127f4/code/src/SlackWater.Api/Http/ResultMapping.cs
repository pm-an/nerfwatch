using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

internal static class ResultMapping
{
    private const string ViolationsKey = "violations";

    public static ActionResult<T> ToAnswer<T>(this Result<T> result, int successStatus = StatusCodes.Status200OK) =>
        result.Failure is { } failure ? ToProblem(failure) : new ObjectResult(result.Value) { StatusCode = successStatus };

    private static ObjectResult ToProblem(Failure failure)
    {
        var problem = failure switch
        {
            Failure.InvalidInput invalid => new ValidationProblemDetails(invalid.Errors.ToDictionary())
            {
                Status = StatusCodes.Status400BadRequest,
                Title = ProblemTitles.InvalidInput,
            },
            Failure.UnknownCall => Problem(StatusCodes.Status404NotFound, ProblemTitles.UnknownCall),
            Failure.StaleRevision => Problem(StatusCodes.Status409Conflict, ProblemTitles.StaleRevision),
            Failure.CancelledCall => Problem(StatusCodes.Status409Conflict, ProblemTitles.CancelledCall),
            Failure.BrokenRules broken => BrokenRules(broken),
            _ => throw new InvalidOperationException($"There is no answer for {failure.GetType().Name}."),
        };
        return new ObjectResult(problem) { StatusCode = problem.Status };
    }

    private static ProblemDetails Problem(int status, string title) => new() { Status = status, Title = title };

    private static ProblemDetails BrokenRules(Failure.BrokenRules broken)
    {
        var problem = Problem(StatusCodes.Status422UnprocessableEntity, ProblemTitles.BrokenRules);
        problem.Extensions[ViolationsKey] = broken.Codes;
        return problem;
    }
}
