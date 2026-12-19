using Microsoft.AspNetCore.Mvc;

using PRLab.Application.Results;
using PRLab.Application.Results.APIResults;

namespace PRLab.API.Modularity;

public record ActionResultInfo(string nameOfAction, Guid id)
{
       
}

public static class APIResultValidation
{
    public static ActionResult ToHttpFailure<T>(this ControllerBase controller, Result<T> result)
    {
        var error = result.Error ?? throw new InvalidOperationException("The application result does not contain an expected failure.");
        return error.Kind switch
        {
            ApplicationErrorKind.Validation => ValidationFailure(controller, error),
            ApplicationErrorKind.NotFound => error.Message is null ? controller.NotFound() : controller.NotFound(error.Message),
            ApplicationErrorKind.Conflict => controller.Conflict(error.Message),
            ApplicationErrorKind.Unauthorized => error.Message is null ? controller.Unauthorized() : controller.Unauthorized(error.Message),
            ApplicationErrorKind.Forbidden => controller.StatusCode(StatusCodes.Status403Forbidden, error.Message),
            _ => throw new InvalidOperationException($"Unsupported application error kind: {error.Kind}.")
        };
    }

    public static IActionResult ValidateResult<T>(ControllerBase controller, APIResult<T> result, ActionResultInfo? actionResultInfo = null)
    {
        return (result.Status) switch
        {
            ApiResultStatus.Found or ApiResultStatus.Updated => result.Value != null
                ? controller.Ok(result.Value!)
                : controller.NotFound(),
            ApiResultStatus.Created => result.Value != null && actionResultInfo != null
                ? controller.CreatedAtAction(
                    actionResultInfo.nameOfAction, 
                    new { id = actionResultInfo.id}, 
                    result.Value)
                : controller.Problem(result.GetErrorMessage()),
            ApiResultStatus.Deleted => controller.NoContent(),
            ApiResultStatus.NotFound => controller.NotFound(result.GetErrorMessage()),
            ApiResultStatus.NotDeleted => controller.NotFound(result.GetErrorMessage()),
            ApiResultStatus.BadRequest => controller.BadRequest(result.GetErrorMessage()),
            ApiResultStatus.Unauthorized => controller.Unauthorized(result.GetErrorMessage()),
            ApiResultStatus.Forbidden => controller.Forbid(),
            ApiResultStatus.Conflict => controller.Conflict(result.GetErrorMessage()),
            _ => controller.Problem(result.GetErrorMessage())
        };
    }

    private static ActionResult ValidationFailure(ControllerBase controller, ApplicationError error)
    {
        if (error.ValidationErrors.IsEmpty)
        {
            return controller.BadRequest(error.Message);
        }

        foreach (var field in error.ValidationErrors)
        {
            foreach (var message in field.Value)
            {
                controller.ModelState.AddModelError(field.Key, message);
            }
        }

        return controller.ValidationProblem(controller.ModelState);
    }
}

