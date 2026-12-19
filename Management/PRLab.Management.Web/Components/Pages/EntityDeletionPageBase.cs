using Fluxor;
using Fluxor.Blazor.Web.Components;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Models.Navigation;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Components.Pages;

public abstract class EntityDeletionPageBase<TState> : FluxorComponent
{
    private readonly HashSet<Guid> confirmingDeletes = [];
    private readonly Dictionary<Guid, PendingDeletion> pendingDeletes = [];

    [Inject]
    protected IState<TState> State { get; set; } = default!;

    [Inject]
    protected IDispatcher Dispatcher { get; set; } = default!;

    [Inject]
    protected IDialogService DialogService { get; set; } = default!;

    [Inject]
    protected NavigationManager Navigation { get; set; } = default!;

    [Inject]
    protected ISnackbar Snackbar { get; set; } = default!;

    protected abstract EntityPageDefinition PageDefinition { get; }
    protected abstract LoadingState? GetDeletionState(Guid id);
    protected abstract (object Action, Guid RequestId) CreateDeletionAction(Guid id);

    protected virtual bool IsDeletionAllowed(Guid id) => true;

    protected bool IsDeletionBusy(Guid id) =>
        confirmingDeletes.Contains(id) || pendingDeletes.ContainsKey(id) || GetDeletionState(id)?.IsLoading == true;

    protected bool CanDelete(Guid id) =>
        !IsDeletionBusy(id) && GetDeletionState(id)?.IsLoaded != true && IsDeletionAllowed(id);

    protected async Task DeleteAsync(Guid id, string name, Func<bool> isAvailable, Action? onSuccess = null)
    {
        if (!CanDelete(id) || !isAvailable() || !confirmingDeletes.Add(id))
        {
            return;
        }

        var originatingUri = Navigation.Uri;
        try
        {
            var confirmed = await PRLabConfirmationDialog.ShowAsync(
                DialogService,
                ManagementLabels.Messages.ConfirmDeleteTitle,
                PageDefinition.Messages.GetConfirmDeleteMessage(name),
                ManagementLabels.Actions.Delete,
                confirmationColor: Color.Error);

            if (!confirmed || Navigation.Uri != originatingUri || !isAvailable() ||
                GetDeletionState(id) is { IsLoading: true } or { IsLoaded: true } || !IsDeletionAllowed(id))
            {
                return;
            }

            var (action, requestId) = CreateDeletionAction(id);
            pendingDeletes.Add(id, new PendingDeletion(requestId, originatingUri, onSuccess));
            Dispatcher.Dispatch(action);
        }
        finally
        {
            confirmingDeletes.Remove(id);
        }
    }

    protected void CompleteDelete(Guid id, Guid requestId, string? errorMessage = null)
    {
        if (!pendingDeletes.TryGetValue(id, out var pending) || pending.RequestId != requestId ||
            GetDeletionState(id)?.RequestId != requestId)
        {
            return;
        }

        pendingDeletes.Remove(id);
        if (errorMessage is not null)
        {
            Snackbar.Add(errorMessage, Severity.Error);
            return;
        }

        Snackbar.Add(PageDefinition.Messages.Deleted, Severity.Success);
        if (Navigation.Uri == pending.OriginatingUri)
        {
            pending.OnSuccess?.Invoke();
        }
    }

    private sealed record PendingDeletion(Guid RequestId, string OriginatingUri, Action? OnSuccess);
}
