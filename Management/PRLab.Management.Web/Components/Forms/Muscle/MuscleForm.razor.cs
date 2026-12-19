using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Muscle;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Components.Forms.Muscle;

public partial class MuscleForm
{
    private EditContext? previousContext;
    private MuscleFunction? selectedFunction;

    [Parameter, EditorRequired]
    public MuscleFormModel Model { get; set; } = default!;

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

    private IEnumerable<MuscleFunction> AvailableFunctions =>
        Enum.GetValues<MuscleFunction>().Where(function => Model.Functions.All(assignment => assignment.Function != function));

    protected override void OnParametersSet()
    {
        if (previousContext != EditContext)
        {
            previousContext = EditContext;
            selectedFunction = null;
        }
    }

    private void AddFunction()
    {
        if (LoadingState.IsLoading || selectedFunction is not { } function || !AvailableFunctions.Contains(function))
        {
            return;
        }

        Model.Functions.Add(new MuscleFunctionFormModel(function, MuscleFunctionRole.Primary));
        selectedFunction = null;
        NotifyFunctionsChanged();
    }

    private void RemoveFunction(MuscleFunction function)
    {
        if (!LoadingState.IsLoading && Model.Functions.RemoveAll(assignment => assignment.Function == function) > 0)
        {
            NotifyFunctionsChanged();
        }
    }

    private void ChangeRole(MuscleFunction function, MuscleFunctionRole role)
    {
        if (LoadingState.IsLoading || !Enum.IsDefined(role))
        {
            return;
        }

        var index = Model.Functions.FindIndex(assignment => assignment.Function == function);
        if (index >= 0 && Model.Functions[index].Role != role)
        {
            Model.Functions[index] = Model.Functions[index] with { Role = role };
            NotifyFunctionsChanged();
        }
    }

    private void NotifyFunctionsChanged() =>
        EditContext.NotifyFieldChanged(new FieldIdentifier(Model, nameof(MuscleFormModel.Functions)));
}
