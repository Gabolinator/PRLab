using Fluxor;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Common.Import;
using PRLab.Management.Web.Models.ErrorHandling;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Import;

public sealed class EntityImportEffects(
    IEnumerable<IEntityImportAdapter> adapters, IState<EntityImportState> state, IAppLogger logger) : IDisposable
{
    private readonly EffectRequestTracker<string> tracker = new();
    private readonly EffectRequestExecutor executor = new(logger, nameof(EntityImportEffects));

    [EffectMethod]
    public async Task PreviewAsync(PreviewImportAction action, IDispatcher dispatcher)
    {
        var snapshot = state.Value;
        if (!tracker.TryStart("preview", action.RequestId, snapshot.PreviewLoading.IsActiveRequest))
        {
            return;
        }

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(action.CancellationToken, tracker.Token);
        await executor.ExecuteAsync(linked.Token,
            ct => Adapter(snapshot).PreviewAsync(snapshot.File!.Json, snapshot.Mode, ct),
            preview => dispatcher.Dispatch(new PreviewImportSuccessAction(action.RequestId, preview)),
            exception => dispatcher.Dispatch(new PreviewImportFailureAction(action.RequestId,
                ApiErrorHandler.Handle(exception, new ApiErrorContext { UnexpectedFailureMessage = "Unable to preview the import. Try again." }))));
    }

    [EffectMethod]
    public Task ExecuteAsync(ExecuteImportAction action, IDispatcher dispatcher)
    {
        var snapshot = state.Value;
        if (!tracker.TryStart("execute", action.RequestId, snapshot.ExecutionLoading.IsActiveRequest))
        {
            return Task.CompletedTask;
        }

        return executor.ExecuteAsync(tracker.Token,
            ct => Adapter(snapshot).ExecuteAsync(snapshot.File!.Json, snapshot.Mode, action.SelectedIds, ct),
            batch =>
            {
                dispatcher.Dispatch(new ExecuteImportSuccessAction(action.RequestId, batch));
                if (batch.Committed)
                {
                    Adapter(snapshot).Refresh(dispatcher);
                }
            },
            exception => dispatcher.Dispatch(new ExecuteImportFailureAction(action.RequestId,
                ApiErrorHandler.Handle(exception, new ApiErrorContext { UnexpectedFailureMessage = "Unable to confirm the import. Preview the current catalog before retrying." }))));
    }

    public void Dispose() => tracker.Dispose();

    private IEntityImportAdapter Adapter(EntityImportState snapshot) =>
        adapters.Single(adapter => adapter.EntityType == snapshot.EntityType);
}
