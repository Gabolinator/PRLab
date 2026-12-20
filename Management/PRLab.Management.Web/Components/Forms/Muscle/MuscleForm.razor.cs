using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Muscle;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Components.Forms.Muscle;

public partial class MuscleForm
{
    private EditContext? previousContext;
    private MuscleFunction? selectedFunction;
    private int antagonistPickerVersion;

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

    [Parameter]
    public IReadOnlyCollection<MuscleGetDTO> AntagonistOptions { get; set; } = [];

    [Parameter]
    public LoadingState AntagonistLoadingState { get; set; } = LoadingState.Initial();

    [Parameter]
    public EventCallback OnRefreshAntagonists { get; set; }

    private IEnumerable<MuscleFunction> AvailableFunctions =>
        Enum.GetValues<MuscleFunction>().Where(function => Model.Functions.All(assignment => assignment.Function != function));

    protected override void OnParametersSet()
    {
        if (previousContext != EditContext)
        {
            previousContext = EditContext;
            selectedFunction = null;
            antagonistPickerVersion++;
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

    private Task<IEnumerable<MuscleAntagonistFormModel>> SearchAntagonistsAsync(string? search, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var term = StringNormalization.NormalizeOptionalText(search) ?? string.Empty;
        var matches = AntagonistOptions
            .Where(muscle => muscle.Id != Model.Id && Model.Antagonists.All(selected => selected.Id != muscle.Id))
            .Where(muscle => muscle.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (muscle.LatinName?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (muscle.Aliases?.Any(alias => alias.Contains(term, StringComparison.OrdinalIgnoreCase)) ?? false))
            .OrderBy(muscle => muscle.Name)
            .Select(MuscleMapper.ToAntagonist)
            .ToArray();
        return Task.FromResult<IEnumerable<MuscleAntagonistFormModel>>(matches);
    }

    private static string AntagonistName(MuscleAntagonistFormModel? antagonist) => antagonist?.Name ?? string.Empty;

    private void AddAntagonist(MuscleAntagonistFormModel? antagonist)
    {
        if (LoadingState.IsLoading || AntagonistLoadingState.IsLoading || antagonist is null ||
            antagonist.Id == Model.Id || Model.Antagonists.Any(selected => selected.Id == antagonist.Id) ||
            !AntagonistOptions.Any(muscle => muscle.Id == antagonist.Id))
        {
            return;
        }

        Model.Antagonists.Add(antagonist);
        antagonistPickerVersion++;
        NotifyAntagonistsChanged();
    }

    private void RemoveAntagonist(Guid id)
    {
        if (!LoadingState.IsLoading && Model.Antagonists.RemoveAll(antagonist => antagonist.Id == id) > 0)
        {
            NotifyAntagonistsChanged();
        }
    }

    private void ClearAntagonists()
    {
        if (!LoadingState.IsLoading && Model.Antagonists.Count > 0)
        {
            Model.Antagonists.Clear();
            antagonistPickerVersion++;
            NotifyAntagonistsChanged();
        }
    }

    private void NotifyAntagonistsChanged() =>
        EditContext.NotifyFieldChanged(new FieldIdentifier(Model, nameof(MuscleFormModel.Antagonists)));
}
