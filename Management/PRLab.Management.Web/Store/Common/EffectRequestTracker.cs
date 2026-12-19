namespace PRLab.Management.Web.Store.Common;

public sealed class EffectRequestTracker<TOperation> : IDisposable
    where TOperation : notnull
{
    private readonly CancellationTokenSource cancellationTokenSource = new();
    private readonly Dictionary<TOperation, Guid> lastStartedRequests = [];
    private readonly HashSet<Guid> startedRequests = [];
    private readonly object syncLock = new();

    public CancellationToken Token => cancellationTokenSource.Token;

    public bool TryStart(
        Guid requestId,
        Func<Guid, bool> isActiveRequest)
    {
        lock (syncLock)
        {
            return isActiveRequest(requestId)
                   && startedRequests.Add(requestId);
        }
    }

    public bool TryStart(
        TOperation operation,
        Guid requestId,
        Func<Guid, bool> isActiveRequest)
    {
        lock (syncLock)
        {
            if (!isActiveRequest(requestId))
            {
                return false;
            }

            if (lastStartedRequests.TryGetValue(operation, out var lastRequestId)
                && lastRequestId == requestId)
            {
                return false;
            }

            lastStartedRequests[operation] = requestId;
            return true;
        }
    }

    public bool TryStart(TOperation operation, Guid requestId) =>
        TryStart(operation, requestId, static _ => true);

    public bool TryStart(Guid requestId) =>
        TryStart(requestId, static _ => true);

    public void Dispose()
    {
        cancellationTokenSource.Cancel();
        cancellationTokenSource.Dispose();
    }
}