using PRLab.Management.Web.Common.Dialogs;
using Fluxor;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Models.DataGrid;
using PRLab.Management.Web.Store.Movement;

namespace PRLab.Management.Web.Components.Pages.Movement;

public partial class MovementPage
{
    private readonly Dictionary<Guid, Guid> pendingVisibilityRequests = [];
    private static readonly IReadOnlyList<GridSearchField<MovementGetDTO>> AllSearchFields =
    [
        new("name", movement => [movement.Name]),
        new("description", movement => [movement.Description?.Content]),
        new("aliases", movement => movement.Aliases ?? []),
        new("category", movement => [movement.Category?.Name]),
        new("primaryPattern", movement => [movement.PrimaryPattern?.ToString()]),
    ];

    protected override void OnInitialized()
    {
        base.OnInitialized();

        SubscribeToAction<ChangeMovementVisibilitySuccessAction>(action =>
        {
            if (CompleteVisibilityRequest(action.MovementId, action.RequestId))
            {
                Snackbar.Add(ManagementPages.Movement.Messages.VisibilityUpdated, Severity.Success);
            }
        });
        SubscribeToAction<ChangeMovementVisibilityFailureAction>(action =>
        {
            if (CompleteVisibilityRequest(action.MovementId, action.RequestId))
            {
                Snackbar.Add(action.Error.Message, Severity.Error);
            }
        });

        var loadingState = MovementState.Value.ListLoadingState;
        if (loadingState is { IsLoaded: false, IsLoading: false })
        {
            LoadMovement();
        }
    }

    private void ImportMovement() => Navigation.NavigateTo(ManagementRoutes.Import.ForEntity(nameof(EntityType.Movement), ManagementRoutes.Movement.List));

    private Task ExportMovementAsync(IReadOnlyCollection<MovementGetDTO> selection) =>
        DialogService.ShowEntityExportAsync(PageDefinition, EntityType.Movement, selection.Select(entity => entity.Id), PRLab.Common.Formatting.EntityExportFileNames.Movement);

    private void LoadMovement() => Dispatcher.Dispatch(new LoadMovementAction());

    private void ChangeVisibility(MovementGetDTO movement, VisibilityScope? visibility)
    {
        if (visibility is null || visibility == movement.Visibility ||
            MovementState.Value.DeletionOperations.GetValueOrDefault(movement.Id)?.IsLoading == true ||
            pendingVisibilityRequests.ContainsKey(movement.Id) ||
            MovementState.Value.VisibilityOperations.GetValueOrDefault(movement.Id)?.LoadingState.IsLoading == true)
        {
            return;
        }

        var action = new ChangeMovementVisibilityAction(movement.Id, visibility.Value);
        pendingVisibilityRequests.Add(movement.Id, action.RequestId);
        Dispatcher.Dispatch(action);
    }

    private Task DeleteMovementAsync(MovementGetDTO movement) =>
        DeleteAsync(movement.Id, movement.Name, () => MovementState.Value.Items.Any(item => item.Id == movement.Id));

    private bool CompleteVisibilityRequest(Guid movementId, Guid requestId)
    {
        if (pendingVisibilityRequests.GetValueOrDefault(movementId) != requestId ||
            MovementState.Value.VisibilityOperations.GetValueOrDefault(movementId)?.LoadingState.RequestId != requestId)
        {
            return false;
        }

        return pendingVisibilityRequests.Remove(movementId);
    }

    private void CreateMovement() => Navigation.NavigateTo(ManagementRoutes.Movement.Create);

    private void EditMovement(MovementGetDTO movement) => EditEntity(movement.Id);

    private void ViewMovement(MovementGetDTO movement) => Navigation.NavigateTo(ManagementRoutes.Movement.GetDetails(movement.Id));
}

