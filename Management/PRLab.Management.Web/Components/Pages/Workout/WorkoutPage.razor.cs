using PRLab.Management.Web.Common.Dialogs;
using Fluxor;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Models.DataGrid;
using PRLab.Management.Web.Store.Workout;

namespace PRLab.Management.Web.Components.Pages.Workout;

public partial class WorkoutPage
{
    private readonly Dictionary<Guid, Guid> pendingVisibilityRequests = [];
    private static readonly IReadOnlyList<GridSearchField<WorkoutGetDTO>> AllSearchFields =
    [
        new("name", workout => [workout.Name]),
        new("description", workout => [workout.Description?.Content]),
        new("blocks", workout => workout.Blocks.Select(assignment => assignment.Block.Name)),
        new("exercises", workout => ExerciseNames(workout)),
    ];

    private static IEnumerable<string> ExerciseNames(WorkoutGetDTO workout) =>
        workout.Blocks.SelectMany(assignment => assignment.Block.Segments)
            .SelectMany(segment => segment.Steps)
            .Select(step => step.Exercise?.Name)
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase);

    protected override void OnInitialized()
    {
        base.OnInitialized();

        SubscribeToAction<ChangeWorkoutVisibilitySuccessAction>(action =>
        {
            if (CompleteVisibilityRequest(action.WorkoutId, action.RequestId))
            {
                Snackbar.Add(ManagementPages.Workout.Messages.VisibilityUpdated, Severity.Success);
            }
        });
        SubscribeToAction<ChangeWorkoutVisibilityFailureAction>(action =>
        {
            if (CompleteVisibilityRequest(action.WorkoutId, action.RequestId))
            {
                Snackbar.Add(action.Error.Message, Severity.Error);
            }
        });

        var loadingState = WorkoutState.Value.ListLoadingState;
        if (loadingState is { IsLoaded: false, IsLoading: false })
        {
            LoadWorkout();
        }
    }

    private Task ExportWorkoutAsync(IReadOnlyCollection<WorkoutGetDTO> selection) =>
        DialogService.ShowEntityExportAsync(PageDefinition, EntityType.Workout, selection.Select(entity => entity.Id), PRLab.Common.Formatting.EntityExportFileNames.Workout);

    private void LoadWorkout() => Dispatcher.Dispatch(new LoadWorkoutAction());

    private void ChangeVisibility(WorkoutGetDTO workout, VisibilityScope? visibility)
    {
        if (visibility is null || visibility == workout.Visibility ||
            WorkoutState.Value.DeletionOperations.GetValueOrDefault(workout.Id)?.IsLoading == true ||
            pendingVisibilityRequests.ContainsKey(workout.Id) ||
            WorkoutState.Value.VisibilityOperations.GetValueOrDefault(workout.Id)?.LoadingState.IsLoading == true)
        {
            return;
        }

        var action = new ChangeWorkoutVisibilityAction(workout.Id, visibility.Value);
        pendingVisibilityRequests.Add(workout.Id, action.RequestId);
        Dispatcher.Dispatch(action);
    }

    private Task DeleteWorkoutAsync(WorkoutGetDTO workout) =>
        DeleteAsync(workout.Id, workout.Name, () => WorkoutState.Value.Items.Any(item => item.Id == workout.Id));

    private bool CompleteVisibilityRequest(Guid workoutId, Guid requestId)
    {
        if (pendingVisibilityRequests.GetValueOrDefault(workoutId) != requestId ||
            WorkoutState.Value.VisibilityOperations.GetValueOrDefault(workoutId)?.LoadingState.RequestId != requestId)
        {
            return false;
        }

        return pendingVisibilityRequests.Remove(workoutId);
    }

    private void ImportWorkout() => Navigation.NavigateTo(ManagementRoutes.Import.ForEntity(nameof(EntityType.Workout), ManagementRoutes.Workout.List));

    private void CreateWorkout() => Navigation.NavigateTo(ManagementRoutes.Workout.Create);

    private void EditWorkout(WorkoutGetDTO workout) => EditEntity(workout.Id);

    private void ViewWorkout(WorkoutGetDTO workout) => Navigation.NavigateTo(ManagementRoutes.Workout.GetDetails(workout.Id));
}
