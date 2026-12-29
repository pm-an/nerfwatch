using Microsoft.AspNetCore.Mvc;
using SlackWater.Application.Common;

namespace SlackWater.Api.Http;

[ApiController]
public abstract class ApiController : ControllerBase
{
    protected ActionResult<T> Answer<T>(Result<T> result, int status = StatusCodes.Status200OK) =>
        result.Match<ActionResult<T>>(value => StatusCode(status, value), failure => Refuse(failure));

    private ObjectResult Refuse(Failure failure)
    {
        var problem = ProblemAnswers.For(failure);
        return StatusCode(problem.Status.GetValueOrDefault(), problem);
    }
}
