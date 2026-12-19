using Fluxor;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Models.DataGrid;
using PRLab.Management.Web.Store.Equipment;

namespace PRLab.Management.Web.Components.Pages.Equipment;

public partial class EquipmentPage
{
    private readonly Dictionary<Guid, Guid> pendingVisibilityRequests = [];
    private readonly HashSet<Guid> confirmingDeletes = [];
    private readonly Dictionary<Guid, Guid> pendingDeletes = [];
    private static readonly IReadOnlyList<GridSearchField<EquipmentGetDTO>> SearchFields =
    [
        new("name", equipment => [equipment.Name]),
        new("description", equipment => [equipment.Descriptor?.Content]),
        new("aliases", equipment => equipment.Aliases ?? []),
    ];

    [Inject]
    private IState<EquipmentState> EquipmentState { get; set; } = default!;

    [Inject]
    private IDispatcher Dispatcher { get; set; } = default!;

    [Inject]
    private IDialogService DialogService { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    protected override void OnInitialized()
    {
        base.OnInitialized();

        SubscribeToAction<DeleteEquipmentSuccessAction>(action =>
        {
            if (CompleteDelete(action.EquipmentId, action.RequestId))
                Snackbar.Add(ManagementLabels.Messages.EquipmentDeleted, Severity.Success);
        });
        SubscribeToAction<DeleteEquipmentFailureAction>(action =>
        {
            if (CompleteDelete(action.EquipmentId, action.RequestId))
                Snackbar.Add(action.Error.Message, Severity.Error);
        });

        SubscribeToAction<ChangeEquipmentVisibilitySuccessAction>(action =>
        {
            if (CompleteVisibilityRequest(action.EquipmentId, action.RequestId))
            {
                Snackbar.Add(ManagementLabels.Messages.EquipmentVisibilityUpdated, Severity.Success);
            }
        });
        SubscribeToAction<ChangeEquipmentVisibilityFailureAction>(action =>
        {
            if (CompleteVisibilityRequest(action.EquipmentId, action.RequestId))
            {
                Snackbar.Add(action.Error.Message, Severity.Error);
            }
        });

        var loadingState = EquipmentState.Value.EquipmentLoadingState;
        if (loadingState is { IsLoaded: false, IsLoading: false })
        {
            LoadEquipment();
        }
    }

    private void LoadEquipment() => Dispatcher.Dispatch(new LoadEquipmentAction());

    private void ChangeVisibility(EquipmentGetDTO equipment, VisibilityScope? visibility)
    {
        if (visibility is null || visibility == equipment.Visibility ||
            EquipmentState.Value.DeletionOperations.GetValueOrDefault(equipment.Id)?.IsLoading == true ||
            pendingVisibilityRequests.ContainsKey(equipment.Id) ||
            EquipmentState.Value.VisibilityOperations.GetValueOrDefault(equipment.Id)?.LoadingState.IsLoading == true)
        {
            return;
        }

        var action = new ChangeEquipmentVisibilityAction(equipment.Id, visibility.Value);
        pendingVisibilityRequests.Add(equipment.Id, action.RequestId);
        Dispatcher.Dispatch(action);
    }

    private async Task DeleteEquipmentAsync(EquipmentGetDTO equipment)
    {
        if (pendingDeletes.ContainsKey(equipment.Id) ||
            EquipmentState.Value.DeletionOperations.GetValueOrDefault(equipment.Id)?.IsLoading == true ||
            EquipmentState.Value.VisibilityOperations.GetValueOrDefault(equipment.Id)?.LoadingState.IsLoading == true ||
            !confirmingDeletes.Add(equipment.Id))
            return;

        try
        {
            if (!await PRLabConfirmationDialog.ShowAsync(DialogService, ManagementLabels.Messages.ConfirmDeleteTitle,
                    string.Format(ManagementLabels.Messages.ConfirmDeleteMessage, equipment.Name), ManagementLabels.Actions.Delete,
                    confirmationColor: Color.Error))
                return;

            if (EquipmentState.Value.VisibilityOperations.GetValueOrDefault(equipment.Id)?.LoadingState.IsLoading == true ||
                !EquipmentState.Value.Equipments.Any(item => item.Id == equipment.Id))
                return;

            var action = new DeleteEquipmentAction(equipment.Id);
            pendingDeletes.Add(equipment.Id, action.RequestId);
            Dispatcher.Dispatch(action);
        }
        finally
        {
            confirmingDeletes.Remove(equipment.Id);
        }
    }

    private bool CompleteDelete(Guid id, Guid requestId) =>
        pendingDeletes.GetValueOrDefault(id) == requestId &&
        EquipmentState.Value.DeletionOperations.GetValueOrDefault(id)?.RequestId == requestId &&
        pendingDeletes.Remove(id);

    private bool CompleteVisibilityRequest(Guid equipmentId, Guid requestId)
    {
        if (pendingVisibilityRequests.GetValueOrDefault(equipmentId) != requestId ||
            EquipmentState.Value.VisibilityOperations.GetValueOrDefault(equipmentId)?.LoadingState.RequestId != requestId)
        {
            return false;
        }

        return pendingVisibilityRequests.Remove(equipmentId);
    }

    private void CreateEquipment() => Navigation.NavigateTo(ManagementRoutes.Equipment.Create);

    private void ViewEquipment(EquipmentGetDTO equipment) => Navigation.NavigateTo(ManagementRoutes.Equipment.GetDetails(equipment.Id));

    private void EditEquipment(EquipmentGetDTO equipment) => Navigation.NavigateTo(ManagementRoutes.Equipment.GetEdit(equipment.Id));

    private Task ShowNotImplementedDialogAsync(string methodName) => DialogService.ShowMessageBox(
        ManagementLabels.Messages.NotImplementedTitle,
        string.Format(ManagementLabels.Messages.NotImplementedMessage, methodName),
        yesText: ManagementLabels.Actions.Close);
}
