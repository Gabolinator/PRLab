using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Equipment;
using PRLab.Management.Web.Models.Navigation;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Equipment;

namespace PRLab.Management.Web.Components.Pages.Equipment;

public abstract class EquipmentFormPageBase : EntityFormPageBase<EquipmentFormModel, EquipmentState>
{
    protected IState<EquipmentState> EquipmentState => EntityState;
    protected override EntityPageDefinition PageDefinition => ManagementPages.Equipment;
    protected override EquipmentFormModel CopyModel(EquipmentFormModel model) => model.Copy();
    protected override string GetModelName(EquipmentFormModel model) => model.Name;
    protected override LoadingState GetSubmissionState(EquipmentState state) => state.EquipmentSubmissionState;
    protected override ImmutableDictionary<string, ImmutableArray<string>> GetValidationErrors(EquipmentState state) => state.SubmissionValidationErrors;

    protected override string? GetValidationField(string field) => field switch
    {
        "name" => nameof(EquipmentFormModel.Name),
        "descriptor" or "descriptor.content" or "description" or "description.content" => nameof(EquipmentFormModel.Description),
        "visibilityscope" => nameof(EquipmentFormModel.Visibility),
        "aliases" => nameof(EquipmentFormModel.Aliases),
        var key when key.StartsWith("aliases[", StringComparison.Ordinal) => nameof(EquipmentFormModel.Aliases),
        _ => null
    };

    protected void UpdateReadOnlyVisibility(VisibilityScope visibility)
    {
        if (Mode == EntityFormMode.Edit && OriginalModel is not null && FormModel is not null)
        {
            OriginalModel.Visibility = visibility;
            FormModel.Visibility = visibility;
        }
    }
}
