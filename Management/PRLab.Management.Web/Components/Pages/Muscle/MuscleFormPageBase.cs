using System.Collections.Immutable;
using Fluxor;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Models.Forms.Muscle;
using PRLab.Management.Web.Models.Navigation;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Muscle;

namespace PRLab.Management.Web.Components.Pages.Muscle;

public abstract class MuscleFormPageBase : EntityFormPageBase<MuscleFormModel, MuscleState>
{
    protected IState<MuscleState> MuscleState => EntityState;
    protected override EntityPageDefinition PageDefinition => ManagementPages.Muscle;
    protected override MuscleFormModel CopyModel(MuscleFormModel model) => model.Copy();
    protected override string GetModelName(MuscleFormModel model) => model.Name;
    protected override LoadingState GetSubmissionState(MuscleState state) => state.MuscleSubmissionState;
    protected override ImmutableDictionary<string, ImmutableArray<string>> GetValidationErrors(MuscleState state) => state.SubmissionValidationErrors;

    protected override void OnInitialized()
    {
        base.OnInitialized();
        if (MuscleState.Value.MuscleLoadingState is { IsLoaded: false, IsLoading: false })
        {
            LoadAntagonistOptions();
        }
    }

    protected void LoadAntagonistOptions() => Dispatcher.Dispatch(new LoadMuscleAction());

    protected override string? GetValidationField(string field) => field switch
    {
        "name" => nameof(MuscleFormModel.Name),
        "latinname" => nameof(MuscleFormModel.LatinName),
        "bodysection" => nameof(MuscleFormModel.BodySection),
        "descriptor" or "descriptor.content" or "description" or "description.content" => nameof(MuscleFormModel.Description),
        "functions" => nameof(MuscleFormModel.Functions),
        "antagonistids" => nameof(MuscleFormModel.Antagonists),
        var key when key.StartsWith("antagonistids[", StringComparison.Ordinal) => nameof(MuscleFormModel.Antagonists),
        var key when key.StartsWith("functions[", StringComparison.Ordinal) || key.StartsWith("functions.", StringComparison.Ordinal) => nameof(MuscleFormModel.Functions),
        _ => null
    };
}
