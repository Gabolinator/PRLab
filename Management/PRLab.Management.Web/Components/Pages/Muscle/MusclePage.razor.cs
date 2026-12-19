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
    private readonly HashSet<Guid> confirmingDeletes = [];
    private readonly Dictionary<Guid, Guid> pendingDeletes = [];
    private static readonly IReadOnlyList<GridSearchField<MuscleGetDTO>> SearchFields =
    [
        new("name", muscle => [muscle.Name, muscle.LatinName]),
        new("description", muscle => [muscle.Description?.Content]),
        new("bodySection", muscle => [muscle.BodySection.ToString()]),
        new("functions", muscle => muscle.Functions.Select(assignment => $"{assignment.Function} {assignment.Role}")),
        new("aliases", muscle => muscle.Aliases ?? [])
    ];

    [Inject]
    private IState<MuscleState> MuscleState { get; set; } = default!;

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

        SubscribeToAction<DeleteMuscleSuccessAction>(action =>
        {
            if (CompleteDelete(action.MuscleId, action.RequestId))
            {
                Snackbar.Add(ManagementPages.Muscle.Messages.Deleted, Severity.Success);
            }
        });
        SubscribeToAction<DeleteMuscleFailureAction>(action =>
        {
            if (CompleteDelete(action.MuscleId, action.RequestId))
            {
                Snackbar.Add(action.Error.Message, Severity.Error);
            }
        });

        if (MuscleState.Value.MuscleLoadingState is { IsLoaded: false, IsLoading: false })
        {
            LoadMuscle();
        }
    }

    private void LoadMuscle() => Dispatcher.Dispatch(new LoadMuscleAction());

    private void CreateMuscle() => Navigation.NavigateTo(ManagementRoutes.Muscle.Create);

    private void ViewMuscle(MuscleGetDTO muscle) => Navigation.NavigateTo(ManagementRoutes.Muscle.GetDetails(muscle.Id));

    private void EditMuscle(MuscleGetDTO muscle) => Navigation.NavigateTo(ManagementRoutes.Muscle.GetEdit(muscle.Id));

    private async Task DeleteMuscleAsync(MuscleGetDTO muscle)
    {
        if (pendingDeletes.ContainsKey(muscle.Id) ||
            MuscleState.Value.DeletionOperations.GetValueOrDefault(muscle.Id)?.IsLoading == true ||
            !confirmingDeletes.Add(muscle.Id))
        {
            return;
        }

        try
        {
            if (!await PRLabConfirmationDialog.ShowAsync(DialogService, ManagementLabels.Messages.ConfirmDeleteTitle,
                    ManagementPages.Muscle.Messages.GetConfirmDeleteMessage(muscle.Name), ManagementLabels.Actions.Delete,
                    confirmationColor: Color.Error) ||
                !MuscleState.Value.Muscles.Any(item => item.Id == muscle.Id))
            {
                return;
            }

            var action = new DeleteMuscleAction(muscle.Id);
            pendingDeletes.Add(muscle.Id, action.RequestId);
            Dispatcher.Dispatch(action);
        }
        finally
        {
            confirmingDeletes.Remove(muscle.Id);
        }
    }

    private bool CompleteDelete(Guid id, Guid requestId) =>
        pendingDeletes.GetValueOrDefault(id) == requestId &&
        MuscleState.Value.DeletionOperations.GetValueOrDefault(id)?.RequestId == requestId &&
        pendingDeletes.Remove(id);
}
