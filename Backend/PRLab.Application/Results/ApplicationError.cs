using System.Collections.Immutable;

namespace PRLab.Application.Results;

public enum ApplicationErrorKind
{
    Validation,
    NotFound,
    Conflict,
    Unauthorized,
    Forbidden
}

public sealed record ApplicationError(ApplicationErrorKind Kind, string? Message = null)
{
    public ImmutableDictionary<string, ImmutableArray<string>> ValidationErrors { get; init; } =
        ImmutableDictionary<string, ImmutableArray<string>>.Empty;

    public static ApplicationError Validation(string field, string message) => new(ApplicationErrorKind.Validation, message)
    {
        ValidationErrors = ImmutableDictionary<string, ImmutableArray<string>>.Empty.Add(field, [message])
    };
}
