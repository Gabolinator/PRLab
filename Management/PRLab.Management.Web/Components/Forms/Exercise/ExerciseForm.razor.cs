using Fluxor;
using Microsoft.Extensions.Options;
using PRLab.Management.Web.Config;
using PRLab.Management.Web.Models.Presentation;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using PRLab.Common.Formatting;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Exercise;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Equipment;
using PRLab.Management.Web.Store.Exercise;
using PRLab.Management.Web.Store.Movement;

namespace PRLab.Management.Web.Components.Forms.Exercise;

public partial class ExerciseForm
{
    private readonly SectionExpansionState sectionExpansion = new();
    private EditContext? previousContext;
    private ValidationMessageStore? referenceMessages;
    private string? aliasText;
    private string? aliasError;

    [Inject] private IOptions<SectionExpansionOptions> ExpansionOptions { get; set; } = default!;
    [Inject] private IState<MovementState> MovementState { get; set; } = default!;
    [Inject] private IState<EquipmentState> EquipmentState { get; set; } = default!;
    [Inject] private IState<ExerciseState> ExerciseState { get; set; } = default!;
    [Inject] private IDispatcher Dispatcher { get; set; } = default!;

    [Parameter, EditorRequired] public ExerciseFormModel Model { get; set; } = default!;
    [Parameter, EditorRequired] public EditContext EditContext { get; set; } = default!;
    [Parameter] public EntityFormMode Mode { get; set; }
    [Parameter] public LoadingState LoadingState { get; set; } = LoadingState.Initial();
    [Parameter] public EventCallback<EditContext> OnSubmit { get; set; }
    [Parameter] public EventCallback OnCancel { get; set; }
    [Parameter] public EventCallback OnReset { get; set; }

    private bool StepsExpandedByDefault => (Mode == EntityFormMode.Create
        ? ExpansionOptions.Value.ExerciseCreate : ExpansionOptions.Value.ExerciseEdit).StepsExpandedByDefault;

    private static string StepTitle(ExerciseStepFormModel step, int position) =>
        step.Movement is { } movement ? $"Step {position + 1} · {movement.Name}" : $"Step {position + 1}";

    private IEnumerable<LoadingState> LookupStates =>
        [MovementState.Value.ListLoadingState, EquipmentState.Value.ListLoadingState, ExerciseState.Value.ListLoadingState];

    protected override void OnInitialized()
    {
        base.OnInitialized();
        LoadLookups();
    }

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (previousContext != EditContext)
        {
            sectionExpansion.Reset();
            previousContext = EditContext;
            referenceMessages = new ValidationMessageStore(EditContext);
            aliasText = null;
            aliasError = null;
        }
    }

    private void LoadLookups()
    {
        if (NeedsLoad(MovementState.Value.ListLoadingState)) Dispatcher.Dispatch(new LoadMovementAction());
        if (NeedsLoad(EquipmentState.Value.ListLoadingState)) Dispatcher.Dispatch(new LoadEquipmentAction());
        if (NeedsLoad(ExerciseState.Value.ListLoadingState)) Dispatcher.Dispatch(new LoadExerciseAction());
    }

    private static bool NeedsLoad(LoadingState state) => !state.IsLoading && (!state.IsLoaded || state.ErrorMessage is not null);

    private void Notify(string property) => EditContext.NotifyFieldChanged(new FieldIdentifier(Model, property));
    private void NotifySteps()
    {
        referenceMessages?.Clear();
        Notify(nameof(Model.Steps));
        EditContext.NotifyValidationStateChanged();
        _ = InvokeAsync(StateHasChanged);
    }

    private async Task SubmitAsync(EditContext context)
    {
        if (context != EditContext || referenceMessages is null)
        {
            return;
        }

        var field = new FieldIdentifier(Model, nameof(Model.Steps));
        referenceMessages.Clear();
        for (var index = 0; index < Model.Steps.Count; index++)
        {
            var step = Model.Steps[index];
            var movement = MovementState.Value.Items.FirstOrDefault(item => item.Id == step.Movement?.Id);
            foreach (var error in step.ValidateReferences(movement, EquipmentState.Value.Items))
            {
                referenceMessages.Add(field, $"Step {index + 1}: {error}");
            }
        }

        EditContext.NotifyValidationStateChanged();
        if (!EditContext.GetValidationMessages(field).Any())
        {
            await OnSubmit.InvokeAsync(context);
        }
    }

    private void AddStep()
    {
        var step = new ExerciseStepFormModel();
        Model.Steps.Add(step);
        sectionExpansion.SetExpanded(step, true);
        NotifySteps();
    }

    private void RemoveStep(ExerciseStepFormModel step)
    {
        if (Model.Steps.Count > 1) Model.Steps.Remove(step);
        NotifySteps();
    }

    private void MoveStep(int index, int offset)
    {
        var target = index + offset;
        if (target < 0 || target >= Model.Steps.Count) return;
        (Model.Steps[index], Model.Steps[target]) = (Model.Steps[target], Model.Steps[index]);
        NotifySteps();
    }
    private void AddAlias()
    {
        var alias = StringNormalization.NormalizeOptionalText(aliasText);
        if (alias is null || alias.Length > 256 || string.IsNullOrEmpty(StringNormalization.NormalizeNameKey(alias)))
        {
            aliasError = "An alias must have a non-empty normalized value of at most 256 characters.";
            return;
        }
        if (Model.Aliases.Any(value => StringNormalization.NormalizeNameKey(value) == StringNormalization.NormalizeNameKey(alias)))
        {
            aliasError = $"Alias '{alias}' already exists.";
            return;
        }
        Model.Aliases.Add(alias);
        aliasText = null;
        aliasError = null;
        Notify(nameof(Model.Aliases));
    }

    private void RemoveAlias(string alias)
    {
        Model.Aliases.Remove(alias);
        aliasError = null;
        Notify(nameof(Model.Aliases));
    }

}

