namespace PRLab.Management.Web.Store.Common;

public sealed record LoadingState
{
    public bool IsLoading { get; private init; }

    public bool IsLoaded { get; private init; }

    public string? ErrorMessage { get; private init; }

    internal Guid? RequestId { get; private init; }

    private LoadingState()
    {
    }

    public static LoadingState Initial() => new();

    public static LoadingState Loading(
        Guid requestId,
        bool isLoaded = false)
    {
        return new LoadingState
        {
            IsLoading = true,
            IsLoaded = isLoaded,
            RequestId = requestId
        };
    }

    public static LoadingState Success(Guid requestId)
    {
        return new LoadingState
        {
            IsLoaded = true,
            RequestId = requestId
        };
    }

    public static LoadingState Failure(
        Guid requestId,
        string errorMessage,
        bool isLoaded = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorMessage);

        return new LoadingState
        {
            IsLoaded = isLoaded,
            ErrorMessage = errorMessage,
            RequestId = requestId
        };
    }

    public bool CanStart(Guid requestId) => !IsLoading && RequestId != requestId;

    public bool IsActiveRequest(Guid requestId) => IsLoading && RequestId == requestId;
}
