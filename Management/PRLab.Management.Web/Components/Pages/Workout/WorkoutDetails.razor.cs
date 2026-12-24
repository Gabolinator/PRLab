using Fluxor;
using Microsoft.Extensions.Options;
using PRLab.Management.Web.Config;
using PRLab.Management.Web.Models.Presentation;
using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Store.Workout;

namespace PRLab.Management.Web.Components.Pages.Workout;

public partial class WorkoutDetails
{
    private Guid? requestedId;
    private Guid requestId;
    private readonly SectionExpansionState sectionExpansion = new();

    [Inject] private IOptions<SectionExpansionOptions> ExpansionOptions { get; set; } = default!;
    private WorkoutDetailsExpansionOptions ExpansionDefaults => ExpansionOptions.Value.WorkoutDetails;

    [Parameter]
    public Guid Id { get; set; }

    private WorkoutGetDTO? Workout => State.Value.DetailsLoadingState.IsLoaded &&
        State.Value.DetailsLoadingState.RequestId == requestId && State.Value.Details?.Id == Id
        ? State.Value.Details : null;

    private string? DetailsError => State.Value.DetailsLoadingState.RequestId == requestId
        ? State.Value.DetailsLoadingState.ErrorMessage
        : State.Value.DeletionOperations.GetValueOrDefault(Id)?.IsLoaded == true
            ? ManagementPages.Workout.Messages.NotFound : null;

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (requestedId != Id)
        {
            sectionExpansion.Reset();
            LoadDetails();
        }
    }

    private Task DeleteCurrentAsync(WorkoutGetDTO workout) =>
        DeleteAsync(workout.Id, workout.Name, () => Id == workout.Id && Workout?.Id == workout.Id,
            () =>
            {
                if (Id == workout.Id)
                {
                    Navigation.NavigateTo(ManagementRoutes.Workout.List);
                }
            });

    private void LoadDetails()
    {
        requestedId = Id;
        var action = new LoadWorkoutDetailsAction(Id);
        requestId = action.RequestId;
        Dispatcher.Dispatch(action);
    }
}
