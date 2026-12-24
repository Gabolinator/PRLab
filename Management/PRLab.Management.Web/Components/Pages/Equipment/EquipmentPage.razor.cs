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
    private static readonly IReadOnlyList<GridSearchField<EquipmentGetDTO>> AllSearchFields =
    [
        new("name", equipment => [equipment.Name]),
        new("description", equipment => [equipment.Descriptor?.Content]),
        new("aliases", equipment => equipment.Aliases ?? []),
    ];

    protected override void OnInitialized()
    {
        base.OnInitialized();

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

        var loadingState = EquipmentState.Value.ListLoadingState;
        if (loadingState is { IsLoaded: false, IsLoading: false })
        {
            LoadEquipment();
        }
    }

    private async Task ExportEquipmentAsync(IReadOnlyCollection<EquipmentGetDTO> selection)
    {
        var ids = selection.Select(equipment => equipment.Id).Distinct().ToArray();
        var parameters = new DialogParameters<PRLabExportDialog>
        {
            { dialog => dialog.SelectedCount, ids.Length },
            { dialog => dialog.DefaultFileName, PRLab.Common.Formatting.SeedExportFileNames.Equipment },
            { dialog => dialog.CreateExportAction, (Guid requestId, CancellationToken ct) => new ExportEquipmentSeedAction(requestId, ids, ct) }
        };
        var reference = await DialogService.ShowAsync<PRLabExportDialog>(
            ManagementLabels.Export.EquipmentTitle, parameters, new DialogOptions { CloseOnEscapeKey = true, BackdropClick = false });
        await reference.Result;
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

    private Task DeleteEquipmentAsync(EquipmentGetDTO equipment) =>
        DeleteAsync(equipment.Id, equipment.Name, () => EquipmentState.Value.Items.Any(item => item.Id == equipment.Id));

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

    private void EditEquipment(EquipmentGetDTO equipment) => EditEntity(equipment.Id);
}
