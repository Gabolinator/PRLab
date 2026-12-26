using PRLab.Management.Web.Common.Dialogs;
using Fluxor;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Models.DataGrid;
using PRLab.Management.Web.Store.Exercise;

namespace PRLab.Management.Web.Components.Pages.Exercise;

public partial class ExercisePage
{
    private readonly Dictionary<Guid, Guid> pendingVisibilityRequests = [];
    private static readonly IReadOnlyList<GridSearchField<ExerciseGetDTO>> AllSearchFields =
    [
        new("name", exercise => [exercise.Name]),
        new("description", exercise => [exercise.Description?.Content]),
        new("aliases", exercise => exercise.Aliases ?? []),
        new("movements", exercise => (exercise.Blocks ?? []).Select(step => step.Movement.Name)),
    ];

    protected override void OnInitialized()
    {
        base.OnInitialized();

        SubscribeToAction<ChangeExerciseVisibilitySuccessAction>(action =>
        {
            if (CompleteVisibilityRequest(action.ExerciseId, action.RequestId))
            {
                Snackbar.Add(ManagementPages.Exercise.Messages.VisibilityUpdated, Severity.Success);
            }
        });
        SubscribeToAction<ChangeExerciseVisibilityFailureAction>(action =>
        {
            if (CompleteVisibilityRequest(action.ExerciseId, action.RequestId))
            {
                Snackbar.Add(action.Error.Message, Severity.Error);
            }
        });

        var loadingState = ExerciseState.Value.ListLoadingState;
        if (loadingState is { IsLoaded: false, IsLoading: false })
        {
            LoadExercise();
        }
    }

    private void ImportExercise() => Navigation.NavigateTo(ManagementRoutes.Import.ForEntity(nameof(EntityType.Exercise), ManagementRoutes.Exercise.List));

    private Task ExportExerciseAsync(IReadOnlyCollection<ExerciseGetDTO> selection) =>
        DialogService.ShowEntityExportAsync(PageDefinition, EntityType.Exercise, selection.Select(entity => entity.Id), PRLab.Common.Formatting.EntityExportFileNames.Exercise);

    private void LoadExercise() => Dispatcher.Dispatch(new LoadExerciseAction());

    private void ChangeVisibility(ExerciseGetDTO exercise, VisibilityScope? visibility)
    {
        if (visibility is null || visibility == exercise.Visibility ||
            ExerciseState.Value.DeletionOperations.GetValueOrDefault(exercise.Id)?.IsLoading == true ||
            pendingVisibilityRequests.ContainsKey(exercise.Id) ||
            ExerciseState.Value.VisibilityOperations.GetValueOrDefault(exercise.Id)?.LoadingState.IsLoading == true)
        {
            return;
        }

        var action = new ChangeExerciseVisibilityAction(exercise.Id, visibility.Value);
        pendingVisibilityRequests.Add(exercise.Id, action.RequestId);
        Dispatcher.Dispatch(action);
    }

    private Task DeleteExerciseAsync(ExerciseGetDTO exercise) =>
        DeleteAsync(exercise.Id, exercise.Name, () => ExerciseState.Value.Items.Any(item => item.Id == exercise.Id));

    private bool CompleteVisibilityRequest(Guid exerciseId, Guid requestId)
    {
        if (pendingVisibilityRequests.GetValueOrDefault(exerciseId) != requestId ||
            ExerciseState.Value.VisibilityOperations.GetValueOrDefault(exerciseId)?.LoadingState.RequestId != requestId)
        {
            return false;
        }

        return pendingVisibilityRequests.Remove(exerciseId);
    }

    private void CreateExercise() => Navigation.NavigateTo(ManagementRoutes.Exercise.Create);

    private void EditExercise(ExerciseGetDTO exercise) => EditEntity(exercise.Id);

    private void ViewExercise(ExerciseGetDTO exercise) => Navigation.NavigateTo(ManagementRoutes.Exercise.GetDetails(exercise.Id));
}


