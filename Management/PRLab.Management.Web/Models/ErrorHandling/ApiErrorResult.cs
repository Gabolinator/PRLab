using System.Collections.Immutable;

namespace PRLab.Management.Web.Models.ErrorHandling;

public sealed record ApiErrorResult(
    string Message,
    ImmutableDictionary<string, ImmutableArray<string>> ValidationErrors,
    int? StatusCode)
{
    public ApiErrorResult(string message, int? statusCode = null)
        : this(message, ImmutableDictionary<string, ImmutableArray<string>>.Empty, statusCode)
    {
    }
}
