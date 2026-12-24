using Fluxor;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Options;
using PRLab.Management.Web.Config;
using PRLab.Management.Web.Models.Presentation;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Equipment;
using PRLab.Management.Web.Store.Exercise;
using PRLab.Management.Web.Store.Movement;

namespace PRLab.Management.Web.Components.Pages.Exercise;

public partial class ExerciseDetails
{
    private Guid? requestedId;
    private Guid requestId;
    private readonly SectionExpansionState sectionExpansion = new();

    [Parameter]
    public Guid Id { get; set; }

    [Inject] private IOptions<SectionExpansionOptions> ExpansionOptions { get; set; } = default!;
    [Inject] private IState<MovementState> MovementState { get; set; } = default!;
    [Inject] private IState<EquipmentState> EquipmentState { get; set; } = default!;

    private IEnumerable<LoadingState> LookupStates =>
        [MovementState.Value.ListLoadingState, EquipmentState.Value.ListLoadingState, ExerciseState.Value.ListLoadingState];

    [SupplyParameterFromQuery(Name = ManagementRoutes.Workout.OriginQuery)]
    public string? OriginWorkout { get; set; }

    private string BackHref => Guid.TryParse(OriginWorkout, out var workoutId) && workoutId != Guid.Empty
        ? ManagementRoutes.Workout.GetDetails(workoutId)
        : ManagementRoutes.Exercise.List;

    private ExerciseGetDTO? Exercise => State.Value.DetailsLoadingState.IsLoaded &&
        State.Value.DetailsLoadingState.RequestId == requestId && State.Value.Details?.Id == Id
        ? State.Value.Details : null;

    private string? DetailsError => State.Value.DetailsLoadingState.RequestId == requestId
        ? State.Value.DetailsLoadingState.ErrorMessage
        : State.Value.DeletionOperations.GetValueOrDefault(Id)?.IsLoaded == true
            ? ManagementPages.Exercise.Messages.NotFound : null;

    protected override void OnInitialized()
    {
        base.OnInitialized();
        LoadLookups();
    }

    private void LoadLookups()
    {
        if (NeedsLoad(MovementState.Value.ListLoadingState)) Dispatcher.Dispatch(new LoadMovementAction());
        if (NeedsLoad(EquipmentState.Value.ListLoadingState)) Dispatcher.Dispatch(new LoadEquipmentAction());
        if (NeedsLoad(ExerciseState.Value.ListLoadingState)) Dispatcher.Dispatch(new LoadExerciseAction());
    }

    private static bool NeedsLoad(LoadingState state) => !state.IsLoading && (!state.IsLoaded || state.ErrorMessage is not null);

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (requestedId != Id)
        {
            sectionExpansion.Reset();
            LoadDetails();
        }
    }

    private Task DeleteCurrentAsync(ExerciseGetDTO exercise) =>
        DeleteAsync(exercise.Id, exercise.Name, () => Id == exercise.Id && Exercise?.Id == exercise.Id,
            () =>
            {
                if (Id == exercise.Id)
                {
                    Navigation.NavigateTo(ManagementRoutes.Exercise.List);
                }
            });

    private void LoadDetails()
    {
        requestedId = Id;
        var action = new LoadExerciseDetailsAction(Id);
        requestId = action.RequestId;
        Dispatcher.Dispatch(action);
    }
}
