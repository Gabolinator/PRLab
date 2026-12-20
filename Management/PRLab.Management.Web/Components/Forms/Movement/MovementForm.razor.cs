using Fluxor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Movement;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Equipment;
using PRLab.Management.Web.Store.Movement;
using PRLab.Management.Web.Store.MovementCategory;
using PRLab.Management.Web.Store.Muscle;

namespace PRLab.Management.Web.Components.Forms.Movement;

public partial class MovementForm
{
    private EditContext? previousContext;
    private string? aliasText;
    private string? aliasError;
    private int musclePickerVersion;

    [Inject] private IState<MovementCategoryState> CategoryState { get; set; } = default!;
    [Inject] private IState<MovementState> MovementState { get; set; } = default!;
    [Inject] private IState<MuscleState> MuscleState { get; set; } = default!;
    [Inject] private IState<EquipmentState> EquipmentState { get; set; } = default!;
    [Inject] private IDispatcher Dispatcher { get; set; } = default!;

    [Parameter, EditorRequired] public MovementFormModel Model { get; set; } = default!;
    [Parameter, EditorRequired] public EditContext EditContext { get; set; } = default!;
    [Parameter] public EntityFormMode Mode { get; set; }
    [Parameter] public LoadingState LoadingState { get; set; } = LoadingState.Initial();
    [Parameter] public EventCallback<EditContext> OnSubmit { get; set; }
    [Parameter] public EventCallback OnCancel { get; set; }
    [Parameter] public EventCallback OnReset { get; set; }

    private IEnumerable<LoadingState> LookupStates =>
        [CategoryState.Value.ListLoadingState, MovementState.Value.ListLoadingState, MuscleState.Value.ListLoadingState, EquipmentState.Value.ListLoadingState];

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
            previousContext = EditContext;
            aliasText = null;
            aliasError = null;
            musclePickerVersion++;
        }
    }

    private void LoadLookups()
    {
        if (NeedsLoad(CategoryState.Value.ListLoadingState)) Dispatcher.Dispatch(new LoadMovementCategoryAction());
        if (NeedsLoad(MovementState.Value.ListLoadingState)) Dispatcher.Dispatch(new LoadMovementAction());
        if (NeedsLoad(MuscleState.Value.ListLoadingState)) Dispatcher.Dispatch(new LoadMuscleAction());
        if (NeedsLoad(EquipmentState.Value.ListLoadingState)) Dispatcher.Dispatch(new LoadEquipmentAction());
    }

    private static bool NeedsLoad(LoadingState state) => !state.IsLoading && (!state.IsLoaded || state.ErrorMessage is not null);

    private Task<IEnumerable<MovementReference>> SearchCategoriesAsync(string? search, CancellationToken ct) =>
        SearchAsync(CategoryState.Value.Items.Select(category => new MovementReference(category.Id, category.Name)), search, ct);

    private Task<IEnumerable<MovementReference>> SearchVariantsAsync(string? search, CancellationToken ct) =>
        SearchAsync(MovementState.Value.Items.Where(movement => movement.Id != Model.Id)
            .Select(movement => new MovementReference(movement.Id, movement.Name)), search, ct);

    private Task<IEnumerable<MovementReference>> SearchMusclesAsync(string? search, CancellationToken ct) =>
        SearchAsync(MuscleState.Value.Items.Where(muscle => Model.Muscles.All(selected => selected.MuscleId != muscle.Id))
            .Select(muscle => new MovementReference(muscle.Id, muscle.Name)), search, ct);

    private static Task<IEnumerable<MovementReference>> SearchAsync(IEnumerable<MovementReference> options, string? search, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var term = StringNormalization.NormalizeOptionalText(search) ?? string.Empty;
        return Task.FromResult<IEnumerable<MovementReference>>(options.Where(option => option.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
            .OrderBy(option => option.Name).ToArray());
    }

    private static string ReferenceName(MovementReference? reference) => reference?.Name ?? string.Empty;

    private void ChangeCategory(MovementReference? category)
    {
        Model.Category = category;
        Notify(nameof(Model.Category));
    }

    private void ChangeVariant(MovementReference? variant)
    {
        if (variant is not null && variant.Id == Model.Id) return;
        Model.VariantOfMovement = variant;
        Notify(nameof(Model.VariantOfMovement));
    }

    private void ChangeWorkTargets(IEnumerable<WorkTargetType>? values)
    {
        Model.AllowedWorkTargetTypes = (values ?? []).Append(Model.DefaultWorkTargetType).Distinct().ToList();
        Notify(nameof(Model.AllowedWorkTargetTypes));
    }

    private void ChangeDefaultTarget(WorkTargetType value)
    {
        Model.DefaultWorkTargetType = value;
        ChangeWorkTargets(Model.AllowedWorkTargetTypes);
        Notify(nameof(Model.DefaultWorkTargetType));
    }

    private void ChangeLoadTargets(IEnumerable<LoadTargetType>? values)
    {
        Model.AllowedLoadTargetTypes = [..values ?? []];
        Notify(nameof(Model.AllowedLoadTargetTypes));
    }

    private void ChangePatterns(IEnumerable<MovementPattern>? values)
    {
        Model.Patterns = [..values ?? []];
        if (Model.PrimaryPattern is { } primary && primary != MovementPattern.Complex && !Model.Patterns.Contains(primary))
        {
            Model.Patterns.Add(primary);
        }
        Notify(nameof(Model.Patterns));
    }

    private void ChangePrimaryPattern(MovementPattern? value)
    {
        Model.PrimaryPattern = value;
        ChangePatterns(Model.Patterns);
        Notify(nameof(Model.PrimaryPattern));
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

    private void AddMuscle(MovementReference? muscle)
    {
        if (muscle is null || Model.Muscles.Any(item => item.MuscleId == muscle.Id)) return;
        Model.Muscles.Add(new(muscle.Id, muscle.Name, MuscleRole.Primary));
        musclePickerVersion++;
        Notify(nameof(Model.Muscles));
    }

    private void ChangeMuscleRole(Guid id, MuscleRole role)
    {
        var index = Model.Muscles.FindIndex(muscle => muscle.MuscleId == id);
        if (index < 0) return;
        Model.Muscles[index] = Model.Muscles[index] with { Role = role };
        Notify(nameof(Model.Muscles));
    }

    private void RemoveMuscle(Guid id)
    {
        Model.Muscles.RemoveAll(muscle => muscle.MuscleId == id);
        Notify(nameof(Model.Muscles));
    }

    private IEnumerable<MovementReference> EquipmentOptions(MovementEquipmentFormModel requirement) =>
        requirement.Equipment.Concat(EquipmentState.Value.Items.Select(equipment => new MovementReference(equipment.Id, equipment.Name)))
            .DistinctBy(equipment => equipment.Id).OrderBy(equipment => equipment.Name);

    private void AddRequirement()
    {
        Model.EquipmentRequirements.Add(new());
        NotifyEquipment();
    }

    private void ChangeEquipment(MovementEquipmentFormModel requirement, IEnumerable<MovementReference>? equipment)
    {
        requirement.Equipment = (equipment ?? []).DistinctBy(item => item.Id).ToList();
        NotifyEquipment();
    }

    private void RemoveRequirement(Guid key)
    {
        Model.EquipmentRequirements.RemoveAll(requirement => requirement.Key == key);
        NotifyEquipment();
    }

    private void NotifyEquipment() => Notify(nameof(Model.EquipmentRequirements));

    private void AddPosition()
    {
        Model.ExecutionPositions.Add(new());
        NotifyPositions();
    }

    private void RemovePosition(Guid key)
    {
        Model.ExecutionPositions.RemoveAll(position => position.Key == key);
        NotifyPositions();
    }

    private void NotifyPositions()
    {
        foreach (var entry in Model.DefaultPositions.ToArray())
        {
            if (!Model.ExecutionPositions.Any(position => position.Key == entry.Value && position.Supports(entry.Key)))
                Model.DefaultPositions.Remove(entry.Key);
        }
        Notify(nameof(Model.ExecutionPositions));
        Notify(nameof(Model.DefaultPositions));
    }

    private Guid? GetDefaultPosition(RepPositionExecutionIntent intent) =>
        Model.DefaultPositions.TryGetValue(intent, out var id) ? id : null;

    private void ChangeDefault(RepPositionExecutionIntent intent, Guid? id)
    {
        if (id is { } positionId) Model.DefaultPositions[intent] = positionId;
        else Model.DefaultPositions.Remove(intent);
        Notify(nameof(Model.DefaultPositions));
    }

    private void Notify(string field) => EditContext.NotifyFieldChanged(new FieldIdentifier(Model, field));
}
