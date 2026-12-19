using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.MovementCategory;
using PRLab.Management.Web.Models.Navigation;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.MovementCategory;

namespace PRLab.Management.Web.Components.Pages.MovementCategory;

public abstract class MovementCategoryFormPageBase : EntityFormPageBase<MovementCategoryFormModel, MovementCategoryState>
{
    protected IState<MovementCategoryState> MovementCategoryState => EntityState;
    protected override EntityPageDefinition PageDefinition => ManagementPages.MovementCategory;
    protected override MovementCategoryFormModel CopyModel(MovementCategoryFormModel model) => model with { };
    protected override string GetModelName(MovementCategoryFormModel model) => model.Name;
    protected override LoadingState GetSubmissionState(MovementCategoryState state) => state.MovementCategorySubmissionState;
    protected override ImmutableDictionary<string, ImmutableArray<string>> GetValidationErrors(MovementCategoryState state) => state.SubmissionValidationErrors;

    protected override string? GetValidationField(string field) => field switch
    {
        "name" => nameof(MovementCategoryFormModel.Name),
        "description" or "description.content" => nameof(MovementCategoryFormModel.Description),
        "basecategory" or "basemovementcategory" => nameof(MovementCategoryFormModel.BaseCategory),
        "visibility" or "visibilityscope" => nameof(MovementCategoryFormModel.Visibility),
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
