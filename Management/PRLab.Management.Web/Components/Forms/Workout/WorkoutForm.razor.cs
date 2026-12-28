using Fluxor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Options;
using PRLab.Management.Web.Config;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Workout;
using PRLab.Management.Web.Models.Presentation;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Equipment;
using PRLab.Management.Web.Store.Exercise;
using PRLab.Management.Web.Store.Movement;
using PRLab.Management.Web.Store.Workout;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutForm
{
    [Inject] private IOptions<SectionExpansionOptions> ExpansionOptions { get; set; } = default!;
    [Inject] private IState<ExerciseState> ExerciseState { get; set; } = default!;
    [Inject] private IState<MovementState> MovementState { get; set; } = default!;
    [Inject] private IState<EquipmentState> EquipmentState { get; set; } = default!;
    [Inject] private IState<WorkoutState> WorkoutState { get; set; } = default!;
    [Inject] private IDispatcher Dispatcher { get; set; } = default!;

    [Parameter, EditorRequired] public WorkoutFormModel Model { get; set; } = default!;
    [Parameter, EditorRequired] public EditContext EditContext { get; set; } = default!;
    [Parameter] public EntityFormMode Mode { get; set; }
    [Parameter] public LoadingState LoadingState { get; set; } = LoadingState.Initial();
    [Parameter] public EventCallback<EditContext> OnSubmit { get; set; }
    [Parameter] public EventCallback OnCancel { get; set; }
    [Parameter] public EventCallback OnReset { get; set; }

    private readonly SectionExpansionState sectionExpansion = new();
    private EditContext? observedEditContext;
    private long draftVersion;

    private WorkoutFormExpansionOptions ExpansionDefaults => Mode == EntityFormMode.Create
        ? ExpansionOptions.Value.WorkoutCreate : ExpansionOptions.Value.WorkoutEdit;

    private WorkoutEditorContext EditorContext => new(LoadingState.IsLoading, NotifyChanged,
        ExerciseState.Value.Items, MovementState.Value.Items, EquipmentState.Value.Items, WorkoutState.Value.Items)
    {
        ExpansionDefaults = ExpansionDefaults
    };

    private IEnumerable<(Guid Id, string Name)> ExistingBlocks =>
        WorkoutState.Value.Items.SelectMany(workout => workout.Blocks.Select(assignment => assignment.Block))
            .DistinctBy(block => block.Id).Select(block => (block.Id, block.Name));

    private IEnumerable<LoadingState> LookupStates =>
        [ExerciseState.Value.ListLoadingState, MovementState.Value.ListLoadingState,
            EquipmentState.Value.ListLoadingState, WorkoutState.Value.ListLoadingState];

    protected override void OnInitialized()
    {
        base.OnInitialized();
        LoadLookups();
    }

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (ReferenceEquals(observedEditContext, EditContext)) return;

        if (observedEditContext is not null) observedEditContext.OnFieldChanged -= DraftChanged;
        observedEditContext = EditContext;
        observedEditContext.OnFieldChanged += DraftChanged;
        draftVersion++;
    }

    private WorkoutDraftDTO CreateFormattingDraft() => WorkoutMapper.ToFormattingDraft(Model);

    private void DraftChanged(object? sender, FieldChangedEventArgs args)
    {
        draftVersion++;
        _ = InvokeAsync(StateHasChanged);
    }

    protected override async ValueTask DisposeAsyncCore(bool disposing)
    {
        if (disposing && observedEditContext is not null)
            observedEditContext.OnFieldChanged -= DraftChanged;
        await base.DisposeAsyncCore(disposing);
    }

    private static WorkoutBlockAssignmentPutDTO NewBlock() => new()
    {
        Block = new WorkoutBlockPutDTO
        {
            Name = string.Empty, BlockType = WorkoutBlockType.Custom,
            RepeatPrescription = new BlockRepeatPrescription { RepeatCount = 1 }, Segments = new List<WorkoutBlockSegmentPutDTO>()
        }
    };

    private static bool NeedsLoad(LoadingState state) => !state.IsLoading && (!state.IsLoaded || state.ErrorMessage is not null);

    private void LoadLookups()
    {
        if (NeedsLoad(ExerciseState.Value.ListLoadingState)) Dispatcher.Dispatch(new LoadExerciseAction());
        if (NeedsLoad(MovementState.Value.ListLoadingState)) Dispatcher.Dispatch(new LoadMovementAction());
        if (NeedsLoad(EquipmentState.Value.ListLoadingState)) Dispatcher.Dispatch(new LoadEquipmentAction());
        if (NeedsLoad(WorkoutState.Value.ListLoadingState)) Dispatcher.Dispatch(new LoadWorkoutAction());
    }

    private void NotifyChanged()
    {
        EditContext.NotifyFieldChanged(new FieldIdentifier(Model, nameof(Model.Blocks)));
        EditContext.NotifyFieldChanged(new FieldIdentifier(Model, nameof(Model.EstimatedDuration)));
        _ = InvokeAsync(StateHasChanged);
    }

    private string BlockTitle(WorkoutBlockAssignmentPutDTO assignment)
    {
        var name = assignment.Block?.Name;
        if (assignment.Block is null)
        {
            name = ExistingBlocks.FirstOrDefault(block => block.Id == assignment.WorkoutBlockId).Name;
        }

        return string.IsNullOrWhiteSpace(name) ? assignment.Block is null ? "Existing block" : "New block" : name;
    }

    private void AddExistingBlock(Guid? id)
    {
        if (id is not { } blockId) return;
        Model.Blocks.Add(new WorkoutBlockAssignmentPutDTO { WorkoutBlockId = blockId });
        NotifyChanged();
    }
}
