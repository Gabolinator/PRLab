using PRLab.Management.Web.Common.Dialogs;
using Fluxor;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Models.DataGrid;
using PRLab.Management.Web.Store.Muscle;

namespace PRLab.Management.Web.Components.Pages.Muscle;

public partial class MusclePage
{
    private static readonly IReadOnlyList<GridSearchField<MuscleGetDTO>> AllSearchFields =
    [
        new("name", muscle => [muscle.Name]),
        new("latinName", muscle => [muscle.LatinName]),
        new("description", muscle => [muscle.Description?.Content]),
        new("bodySection", muscle => [muscle.BodySection.ToString()]),
        new("functions", muscle => muscle.Functions.Select(assignment => $"{assignment.Function} {assignment.Role}")),
        new("aliases", muscle => muscle.Aliases ?? [])
    ];

    protected override void OnInitialized()
    {
        base.OnInitialized();

        if (MuscleState.Value.ListLoadingState is { IsLoaded: false, IsLoading: false })
        {
            LoadMuscle();
        }
    }

    private void ImportMuscle() => Navigation.NavigateTo(ManagementRoutes.Import.ForEntity(nameof(EntityType.Muscle), ManagementRoutes.Muscle.List));

    private Task ExportMuscleAsync(IReadOnlyCollection<MuscleGetDTO> selection) =>
        DialogService.ShowEntityExportAsync(PageDefinition, EntityType.Muscle, selection.Select(entity => entity.Id), PRLab.Common.Formatting.EntityExportFileNames.Muscle);

    private void LoadMuscle() => Dispatcher.Dispatch(new LoadMuscleAction());

    private void CreateMuscle() => Navigation.NavigateTo(ManagementRoutes.Muscle.Create);

    private void ViewMuscle(MuscleGetDTO muscle) => Navigation.NavigateTo(ManagementRoutes.Muscle.GetDetails(muscle.Id));

    private void EditMuscle(MuscleGetDTO muscle) => EditEntity(muscle.Id);

    private Task DeleteMuscleAsync(MuscleGetDTO muscle) =>
        DeleteAsync(muscle.Id, muscle.Name, () => MuscleState.Value.Items.Any(item => item.Id == muscle.Id));

}
