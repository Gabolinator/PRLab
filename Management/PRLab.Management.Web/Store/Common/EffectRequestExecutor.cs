using PRLab.Common.Logging;

namespace PRLab.Management.Web.Store.Common;

public sealed class EffectRequestExecutor
{
    private readonly IAppLogger logger;
    private readonly string source;

    public EffectRequestExecutor(IAppLogger logger, string source)
    {
        this.logger = logger;
        this.source = source;
    }

    public Task ExecuteAsync(
        CancellationToken ct,
        Func<CancellationToken, Task> execute,
        Action onSuccess,
        Action<Exception> onFailure)
    {
        return ExecuteAsync(
            ct,
            execute: async token =>
            {
                await execute(token);
                return true;
            },
            onSuccess: _ => onSuccess(),
            onFailure: onFailure);
    }
    
    public async Task ExecuteAsync<TResult>(
        CancellationToken ct,
        Func<CancellationToken, Task<TResult>> execute,
        Action<TResult> onSuccess,
        Action<Exception> onFailure)
    {
        try
        {
            var result = await execute(ct);

            ct.ThrowIfCancellationRequested();

            onSuccess(result);
        }
        catch (OperationCanceledException)
            when (ct.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            logger.LogError(source, exception.ToString());

            if (!ct.IsCancellationRequested)
            {
                onFailure(exception);
            }
        }
    }
}