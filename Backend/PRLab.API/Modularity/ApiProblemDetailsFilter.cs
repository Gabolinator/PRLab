using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace PRLab.API.Modularity;

internal sealed class ApiProblemDetailsFilter(ProblemDetailsFactory factory) : IAlwaysRunResultFilter, IOrderedFilter
{
    // Run before MVC's client error filter so all 400s use the validation shape.
    public int Order => -2100;

    public void OnResultExecuting(ResultExecutingContext context)
    {
        var status = (context.Result as IStatusCodeActionResult)?.StatusCode;
        if (status is null or < 400 || context.Result is ObjectResult { Value: ProblemDetails })
        {
            return;
        }

        var detail = status < 500 ? (context.Result as ObjectResult)?.Value as string : null;
        ProblemDetails problem;
        if (status == StatusCodes.Status400BadRequest)
        {
            var errors = new ModelStateDictionary();
            if (detail is not null)
            {
                errors.AddModelError("request", detail);
            }

            problem = factory.CreateValidationProblemDetails(context.HttpContext, errors, status);
        }
        else
        {
            problem = factory.CreateProblemDetails(context.HttpContext, status, detail: detail);
        }

        context.Result = new ObjectResult(problem)
        {
            StatusCode = status,
            ContentTypes = { PRLabApiConventions.ProblemJson }
        };
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }
}
