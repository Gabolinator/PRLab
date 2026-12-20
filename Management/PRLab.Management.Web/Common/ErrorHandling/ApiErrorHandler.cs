using System.Collections.Immutable;
using System.Net;
using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Models.ErrorHandling;

namespace PRLab.Management.Web.Common.ErrorHandling;

public static class ApiErrorHandler
{
    public static ApiErrorResult Handle(Exception exception, ApiErrorContext? context = null)
    {
        ArgumentNullException.ThrowIfNull(exception);

        var statusCode = (exception as ApiException)?.StatusCode;
        var status = (HttpStatusCode?)statusCode;
        context ??= new ApiErrorContext();

        if (status is HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity)
        {
            var validationMessage = ResolveMessage(context.ValidationFailedMessage, ManagementLabels.Messages.InvalidRequest);
            var message = ResolveMessage(GetValidationDetail(exception), validationMessage);
            return new ApiErrorResult(message, GetValidationErrors(exception), statusCode);
        }

        var generalMessage = status switch
        {
            HttpStatusCode.Unauthorized => ResolveMessage(context.AuthenticationRequiredMessage, ManagementLabels.Messages.AuthenticationRequired),
            HttpStatusCode.Forbidden => ResolveMessage(context.AuthorizationFailedMessage, ManagementLabels.Messages.AuthorizationFailed),
            HttpStatusCode.NotFound => ResolveMessage(context.NotFoundMessage, ManagementLabels.Messages.ResourceNotFound),
            HttpStatusCode.Conflict => ResolveMessage(context.ConflictMessage, ManagementLabels.Messages.Conflict),
            HttpStatusCode.TooManyRequests => ManagementLabels.Messages.TooManyRequests,
            _ => ResolveMessage(context.UnexpectedFailureMessage, ManagementLabels.Messages.OperationFailed)
        };

        return new ApiErrorResult(generalMessage, statusCode);
    }

    private static string? GetValidationDetail(Exception exception) => exception switch
    {
        ApiException<ValidationProblemDetails> { Result: { Status: null or 400 or 422 } validation } => validation.Detail,
        ApiException<ProblemDetails> { Result: { Status: null or 400 or 422 } problem } => problem.Detail,
        _ => null
    };

    private static ImmutableDictionary<string, ImmutableArray<string>> GetValidationErrors(Exception exception)
    {
        if (exception is not ApiException<ValidationProblemDetails> { Result: { Status: null or 400 or 422, Errors: { Count: > 0 } errors } })
        {
            return ImmutableDictionary<string, ImmutableArray<string>>.Empty;
        }

        return errors.ToImmutableDictionary(
            error => error.Key,
            error => error.Value?.ToImmutableArray() ?? ImmutableArray<string>.Empty,
            StringComparer.Ordinal);
    }

    private static string ResolveMessage(string? message, string fallback) => StringNormalization.NormalizeOptionalText(message) ?? fallback;
}
