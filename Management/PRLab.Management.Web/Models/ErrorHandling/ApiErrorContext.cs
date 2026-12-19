namespace PRLab.Management.Web.Models.ErrorHandling;

public sealed record ApiErrorContext
{
    public string? NotFoundMessage { get; init; }
    public string? AuthenticationRequiredMessage { get; init; }
    public string? AuthorizationFailedMessage { get; init; }
    public string? ConflictMessage { get; init; }
    public string? ValidationFailedMessage { get; init; }
    public string? UnexpectedFailureMessage { get; init; }
}
