using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Movement;
using PRLab.Management.Web.Models.Navigation;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Movement;

namespace PRLab.Management.Web.Components.Pages.Movement;

public abstract class MovementFormPageBase : EntityFormPageBase<MovementFormModel, MovementState>
{
    protected IState<MovementState> MovementState => EntityState;
    protected override EntityPageDefinition PageDefinition => ManagementPages.Movement;
    protected override MovementFormModel CopyModel(MovementFormModel model) => model.Copy();
    protected override string GetModelName(MovementFormModel model) => model.Name;
    protected override LoadingState GetSubmissionState(MovementState state) => state.SubmissionLoadingState;
    protected override ImmutableDictionary<string, ImmutableArray<string>> GetValidationErrors(MovementState state) => state.SubmissionValidationErrors;

    protected override string? GetValidationField(string field) => field.Split('[', '.')[0] switch
    {
        "name" => nameof(MovementFormModel.Name),
        "description" or "descriptor" => nameof(MovementFormModel.Description),
        "movementcategoryid" => nameof(MovementFormModel.Category),
        "variantofmovementid" => nameof(MovementFormModel.VariantOfMovement),
        "defaultworktargettype" => nameof(MovementFormModel.DefaultWorkTargetType),
        "allowedworktargettypes" => nameof(MovementFormModel.AllowedWorkTargetTypes),
        "allowedloadtargettypes" => nameof(MovementFormModel.AllowedLoadTargetTypes),
        "visibility" => nameof(MovementFormModel.Visibility),
        "laterality" => nameof(MovementFormModel.Laterality),
        "technique" => nameof(MovementFormModel.Technique),
        "primarypattern" => nameof(MovementFormModel.PrimaryPattern),
        "patterns" => nameof(MovementFormModel.Patterns),
        "aliases" => nameof(MovementFormModel.Aliases),
        "equipmentrequirements" => nameof(MovementFormModel.EquipmentRequirements),
        "muscles" => nameof(MovementFormModel.Muscles),
        "executionpositions" => nameof(MovementFormModel.ExecutionPositions),
        "defaultpausepositionname" or "defaultexecutionpositions" => nameof(MovementFormModel.DefaultPositions),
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
