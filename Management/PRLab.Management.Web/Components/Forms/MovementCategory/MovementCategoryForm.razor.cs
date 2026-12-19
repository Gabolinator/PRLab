using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.MovementCategory;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Components.Forms.MovementCategory;

public partial class MovementCategoryForm
{
    [Parameter, EditorRequired]
    public MovementCategoryFormModel Model { get; set; } = default!;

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

}

