using Fluxor;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Models.DataGrid;
using PRLab.Management.Web.Store.Equipment;

namespace PRLab.Management.Web.Components.Pages.Equipment;

public partial class EquipmentPage
{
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

    protected override void OnInitialized()
    {
        base.OnInitialized();

        var loadingState = EquipmentState.Value.EquipmentLoadingState;
        if (loadingState is { IsLoaded: false, IsLoading: false })
        {
            LoadEquipment();
        }
    }

    private void LoadEquipment() => Dispatcher.Dispatch(new LoadEquipmentAction());

    private void CreateEquipment() => Navigation.NavigateTo(ManagementRoutes.Equipment.Create);

    private void EditEquipment(EquipmentGetDTO equipment) => Navigation.NavigateTo(ManagementRoutes.Equipment.GetEdit(equipment.Id));

    private Task ShowNotImplementedDialogAsync(string methodName) => DialogService.ShowMessageBox(
        ManagementLabels.Messages.NotImplementedTitle,
        string.Format(ManagementLabels.Messages.NotImplementedMessage, methodName),
        yesText: ManagementLabels.Actions.Close);
}
