using Fluxor;
using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.Presentation.Workout;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Equipment;
using PRLab.Management.Web.Store.Movement;

namespace PRLab.Management.Web.Components.Pages.Workout;

public partial class WorkoutStructureDetails
{
    [Parameter, EditorRequired] public WorkoutGetDTO Workout { get; set; } = default!;
    [Inject] private IState<MovementState> MovementState { get; set; } = default!;
    [Inject] private IState<EquipmentState> EquipmentState { get; set; } = default!;
    [Inject] private IDispatcher Dispatcher { get; set; } = default!;

    private readonly WorkoutSectionExpansion sectionExpansion = new();

    private IEnumerable<LoadingState> LookupStates => [MovementState.Value.ListLoadingState, EquipmentState.Value.ListLoadingState];

    protected override void OnInitialized()
    {
        base.OnInitialized();
        LoadLookups();
    }

    private static bool NeedsLoad(LoadingState state) => !state.IsLoading && (!state.IsLoaded || state.ErrorMessage is not null);

    private void LoadLookups()
    {
        if (NeedsLoad(MovementState.Value.ListLoadingState)) Dispatcher.Dispatch(new LoadMovementAction());
        if (NeedsLoad(EquipmentState.Value.ListLoadingState)) Dispatcher.Dispatch(new LoadEquipmentAction());
    }
}
