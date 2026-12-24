using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Workout;
using PRLab.Management.Web.Models.Navigation;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Workout;

namespace PRLab.Management.Web.Components.Pages.Workout;

public abstract class WorkoutFormPageBase : EntityFormPageBase<WorkoutFormModel, WorkoutState>
{
    protected IState<WorkoutState> WorkoutState => EntityState;
    protected override EntityPageDefinition PageDefinition => ManagementPages.Workout;
    protected override WorkoutFormModel CopyModel(WorkoutFormModel model) => model.Copy();
    protected override string GetModelName(WorkoutFormModel model) => model.Name;
    protected override LoadingState GetSubmissionState(WorkoutState state) => state.SubmissionLoadingState;
    protected override ImmutableDictionary<string, ImmutableArray<string>> GetValidationErrors(WorkoutState state) => state.SubmissionValidationErrors;

    protected override string? GetValidationField(string field) => field switch
    {
        "name" => nameof(WorkoutFormModel.Name),
        "description" or "description.content" => nameof(WorkoutFormModel.Description),
        "visibility" or "visibilityscope" => nameof(WorkoutFormModel.Visibility),
        "estimatedduration" => nameof(WorkoutFormModel.EstimatedDuration),
        _ when field.StartsWith("steps", StringComparison.Ordinal) || field.StartsWith("blocks", StringComparison.Ordinal) => nameof(WorkoutFormModel.Blocks),
        _ => null
    };

    protected void UpdateReadOnlyVisibility(VisibilityScope visibility)
    {
        if (OriginalModel is not null && FormModel is not null)
        {
            OriginalModel.Visibility = visibility;
            FormModel.Visibility = visibility;
        }
    }
}
