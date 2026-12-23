using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Exercise;
using PRLab.Management.Web.Models.Navigation;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Exercise;

namespace PRLab.Management.Web.Components.Pages.Exercise;

public abstract class ExerciseFormPageBase : EntityFormPageBase<ExerciseFormModel, ExerciseState>
{
    protected IState<ExerciseState> ExerciseState => EntityState;
    protected override EntityPageDefinition PageDefinition => ManagementPages.Exercise;
    protected override ExerciseFormModel CopyModel(ExerciseFormModel model) => model.Copy();
    protected override string GetModelName(ExerciseFormModel model) => model.Name;
    protected override LoadingState GetSubmissionState(ExerciseState state) => state.SubmissionLoadingState;
    protected override ImmutableDictionary<string, ImmutableArray<string>> GetValidationErrors(ExerciseState state) => state.SubmissionValidationErrors;

    protected override string? GetValidationField(string field) => field switch
    {
        "name" => nameof(ExerciseFormModel.Name),
        "description" or "description.content" => nameof(ExerciseFormModel.Description),
        "visibility" or "visibilityscope" => nameof(ExerciseFormModel.Visibility),
        "aliases" => nameof(ExerciseFormModel.Aliases),
        _ when field.StartsWith("steps", StringComparison.Ordinal) || field.StartsWith("blocks", StringComparison.Ordinal) => nameof(ExerciseFormModel.Steps),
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
