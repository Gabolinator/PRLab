using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Equipment;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Components.Forms.Equipment;

public partial class EquipmentForm
{
    private EditContext? previousEditContext;
    private string? aliasText;
    private string? aliasError;

    [Parameter, EditorRequired]
    public EquipmentFormModel Model { get; set; } = default!;

    [Parameter, EditorRequired]
    public EditContext EditContext { get; set; } = default!;

    [Parameter]
    public EntityFormMode Mode { get; set; }

    [Parameter]
    public LoadingState LoadingState { get; set; } = LoadingState.Initial();

    [Parameter]
    public EventCallback<EditContext> OnSubmit { get; set; }

    [Parameter]
    public EventCallback OnCancel { get; set; }

    [Parameter]
    public EventCallback OnReset { get; set; }

    protected override void OnParametersSet()
    {
        if (previousEditContext != EditContext)
        {
            previousEditContext = EditContext;
            aliasText = null;
            aliasError = null;
        }
    }

    private void AliasTextChanged(string? value)
    {
        aliasText = value;
        aliasError = null;
    }

    private void AddAlias()
    {
        if (LoadingState.IsLoading)
        {
            return;
        }

        aliasError = Model.AddAlias(aliasText);
        if (aliasError is null)
        {
            aliasText = null;
            NotifyAliasesChanged();
        }
    }

    private void RemoveAlias(string alias)
    {
        if (!LoadingState.IsLoading && Model.Aliases.Remove(alias))
        {
            NotifyAliasesChanged();
        }
    }

    private void ClearAliases()
    {
        if (!LoadingState.IsLoading && Model.Aliases.Count > 0)
        {
            Model.Aliases.Clear();
            NotifyAliasesChanged();
        }
    }

    private void NotifyAliasesChanged() => EditContext.NotifyFieldChanged(new FieldIdentifier(Model, nameof(EquipmentFormModel.Aliases)));
}
