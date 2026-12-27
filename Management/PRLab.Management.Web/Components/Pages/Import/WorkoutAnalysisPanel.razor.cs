using System.Text;
using System.Text.Json;
using Fluxor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.Export;
using PRLab.Management.Web.Models.Forms.Workout;
using PRLab.Management.Web.Store.Equipment;
using PRLab.Management.Web.Store.Exercise;
using PRLab.Management.Web.Store.Movement;
using PRLab.Management.Web.Store.Workout;
using PRLab.Management.Web.Store.WorkoutAnalysis;

namespace PRLab.Management.Web.Components.Pages.Import;

public partial class WorkoutAnalysisPanel
{
    [Inject] private IState<WorkoutAnalysisState> Analysis { get; set; } = default!;
    [Inject] private IState<ExerciseState> Exercises { get; set; } = default!;
    [Inject] private IState<MovementState> Movements { get; set; } = default!;
    [Inject] private IState<EquipmentState> Equipment { get; set; } = default!;
    [Inject] private IState<WorkoutState> Workouts { get; set; } = default!;
    [Inject] private IDispatcher Dispatcher { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private IManagementUsersClient UsersClient { get; set; } = default!;
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public EventCallback<WorkoutReviewGenerationDTO> Handoff { get; set; }
    [Parameter] public EventCallback ReviewChanged { get; set; }

    private WorkoutAnalysisState State => Analysis.Value;
    private bool Busy => Disabled || State.Loading.IsLoading || reading;
    private bool reading;
    private IBrowserFile? source;
    private IBrowserFile? profile;
    private string? profileId;
    private bool uploadProfile;
    private string? localError;
    private string fileName = "workouts.import.json";
    private CancellationTokenSource? operation;
    private Guid? activeId;
    private Guid? lastSession;
    private string? lastDigest;
    private readonly HashSet<Guid> selected = [];
    private readonly Dictionary<object, Guid> elementIds = new(ReferenceEqualityComparer.Instance);
    private IReadOnlyCollection<UserGetDTO> owners = [];

    private WorkoutReviewItemDTO? Active => State.Review?.Workouts.FirstOrDefault(item => item.Id == activeId);
    private bool CanAnalyze => !Busy && source is not null && (uploadProfile ? profile is not null : !string.IsNullOrWhiteSpace(profileId));
    private bool CanGenerate => !Busy && State.Validation is not null && selected.Count > 0 && selected.All(IsValid)
        && ExportFilename.Normalize(fileName, ".import.json") is not null;
    private IEnumerable<(Guid Id, string Name)> ExistingWorkouts => Workouts.Value.Items.Select(item => (item.Id, item.Name));
    private IEnumerable<(Guid Id, string Name)> OwnerOptions => owners.Select(item => (item.Id, item.Name));
    private WorkoutEditorContext EditorContext => new(Busy, Changed, Exercises.Value.Items, Movements.Value.Items,
        Equipment.Value.Items, Workouts.Value.Items)
    {
        ReviewDiagnostics = id => Active is { } item ? ActiveIssues(item.Id).Where(issue => AssociatedWith(item, issue.ElementId, id)).ToArray() : []
    };

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        if (State.Profiles is null)
            Dispatcher.Dispatch(new LoadAnalysisProfiles(Guid.NewGuid(), NewOperation()));
        if (!Exercises.Value.ListLoadingState.IsLoaded) Dispatcher.Dispatch(new LoadExerciseAction());
        if (!Movements.Value.ListLoadingState.IsLoaded) Dispatcher.Dispatch(new LoadMovementAction());
        if (!Equipment.Value.ListLoadingState.IsLoaded) Dispatcher.Dispatch(new LoadEquipmentAction());
        if (!Workouts.Value.ListLoadingState.IsLoaded) Dispatcher.Dispatch(new LoadWorkoutAction());
        try { owners = (await UsersClient.ListUsersAsync()).OrderBy(item => item.Name).ToArray(); }
        catch (ApiException) { }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (profileId is null && State.Profiles is { } available && available.Profiles.Any(item => item.Error is null))
        {
            profileId = available.Profiles.FirstOrDefault(item => item.Error is null && item.Id == available.DefaultProfile)?.Id
                ?? available.Profiles.FirstOrDefault(item => item.Error is null)?.Id;
            StateHasChanged();
        }
        if (State.Review is { } review && review.SessionId != lastSession)
        {
            lastSession = review.SessionId;
            elementIds.Clear();
            NormalizeSequences(review);
            activeId = review.Workouts.FirstOrDefault()?.Id;
            selected.Clear();
            StateHasChanged();
        }
        if (State.Validation is { } validation && validation.Digest != lastDigest)
        {
            lastDigest = validation.Digest;
            selected.Clear();
            selected.UnionWith(State.Review!.Workouts.Where(item => IsValid(item.Id)).Select(item => item.Id));
            StateHasChanged();
        }
        if (State.Generation is { Json: { } json } generation)
        {
            Dispatcher.Dispatch(new AnalysisGenerationConsumed());
            if (generation.Preview is not null)
                await Handoff.InvokeAsync(generation);
            else
            {
                try { await JS.InvokeVoidAsync("prlabExport.download", ExportFilename.Normalize(fileName, ".import.json"), Encoding.UTF8.GetBytes(json), "application/json"); }
                catch (JSException) { localError = "Unable to download Import JSON."; }
            }
        }
    }

    private void ReloadProfiles() => Dispatcher.Dispatch(new LoadAnalysisProfiles(Guid.NewGuid(), NewOperation()));

    private void SetSource(InputFileChangeEventArgs args) => source = args.File;
    private void SetProfile(InputFileChangeEventArgs args) => profile = args.File;

    private async Task AnalyzeAsync()
    {
        if (!CanAnalyze || State.Profiles is not { } limits) return;
        localError = null;
        reading = true;
        var token = NewOperation();
        try
        {
            var sourceBytes = await ReadAsync(source!, limits.MaxWorkbookBytes, token);
            var profileBytes = uploadProfile ? await ReadAsync(profile!, limits.MaxProfileBytes, token) : null;
            await ReviewChanged.InvokeAsync();
            Dispatcher.Dispatch(new AnalyzeWorkoutFile(Guid.NewGuid(), source!.Name, sourceBytes, uploadProfile ? null : profileId,
                uploadProfile ? profile!.Name : null, profileBytes, token));
        }
        catch (OperationCanceledException) { }
        catch (Exception exception) when (exception is IOException or ArgumentException)
        {
            localError = exception.Message;
        }
        finally { reading = false; }
    }

    private static async Task<byte[]> ReadAsync(IBrowserFile file, long limit, CancellationToken ct)
    {
        if (file.Size <= 0 || file.Size > limit) throw new ArgumentException($"{file.Name} is empty or exceeds its upload limit.");
        await using var stream = file.OpenReadStream(limit, ct);
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, ct);
        return buffer.ToArray();
    }

    private void Validate()
    {
        if (Busy || State.Review is null) return;
        NormalizeSequences(State.Review);
        Dispatcher.Dispatch(new ValidateAnalysisReview(Guid.NewGuid(), Snapshot(), NewOperation()));
    }

    private void Generate(bool preview)
    {
        if (!CanGenerate) return;
        Dispatcher.Dispatch(new GenerateAnalysisImport(Guid.NewGuid(), new GenerateWorkoutReviewDTO
        { Review = Snapshot(), Digest = State.Validation!.Digest, SelectedIds = selected.ToArray(), Preview = preview }, NewOperation()));
    }

    private WorkoutAnalysisReviewDTO Snapshot() =>
        JsonSerializer.Deserialize<WorkoutAnalysisReviewDTO>(JsonSerializer.Serialize(State.Review))!;

    private void Changed()
    {
        if (State.Review is null) return;
        NormalizeSequences(State.Review);
        selected.Clear();
        Dispatcher.Dispatch(new AnalysisEdited());
        _ = ReviewChanged.InvokeAsync();
    }

    private void ResolveCorrection(WorkoutReviewItemDTO item, WorkoutReviewDiagnostic issue)
    {
        item.PendingCorrections = (item.PendingCorrections ?? []).Where(candidate => !ReferenceEquals(candidate, issue)).ToList();
        Changed();
    }

    private void SetTarget(WorkoutReviewItemDTO item, Guid? id) { item.UpdateTargetId = id; Changed(); }
    private void SetOwner(WorkoutReviewItemDTO item, Guid? id) { item.OwnerUserId = id; Changed(); }
    private IEnumerable<WorkoutReviewDiagnostic> ActiveIssues(Guid id) => State.Validation?.Diagnostics.Where(issue => issue.WorkoutId == id) ?? [];
    private bool IsValid(Guid id) => State.Validation is not null && !ActiveIssues(id).Any(issue => issue.IsError);
    private string Status(Guid id) => State.Validation is null ? "Needs validation" : IsValid(id) ? "Valid" : "Requires correction";
    private void Select(Guid id, bool value) { if (value && IsValid(id)) selected.Add(id); else selected.Remove(id); }

    private static WorkoutBlockAssignmentPutDTO NewBlock() => new()
    {
        Id = Guid.NewGuid(), Block = new WorkoutBlockPutDTO
        {
            Name = "", BlockType = WorkoutBlockType.Custom, RepeatPrescription = new BlockRepeatPrescription { RepeatCount = 1 },
            Segments = new List<WorkoutBlockSegmentPutDTO>()
        }
    };

    private void NormalizeSequences(WorkoutAnalysisReviewDTO review)
    {
        var present = new HashSet<object>(ReferenceEqualityComparer.Instance);
        foreach (var item in review.Workouts)
        {
            if (item.Origin == DataOrigin.BuiltIn)
            {
                item.OwnerUserId = null;
                item.Visibility = VisibilityScope.Public;
            }
            var existingIds = new HashSet<Guid>();
            var identities = new List<WorkoutReviewElementIdentity>();
            var oldIdentities = item.ElementIdentities?.ToArray() ?? [];
            Guid Track(object element, Guid parent, string field, int index = 0)
            {
                present.Add(element);
                if (!elementIds.TryGetValue(element, out var id))
                {
                    id = oldIdentities.FirstOrDefault(identity => identity.ParentId == parent && identity.Field == field && identity.Index == index)?.Id ?? Guid.NewGuid();
                    if (elementIds.ContainsValue(id) || identities.Any(identity => identity.Id == id)) id = Guid.NewGuid();
                    elementIds[element] = id;
                }
                identities.Add(new WorkoutReviewElementIdentity { Id = id, ParentId = parent, Field = field, Index = index });
                existingIds.Add(id);
                return id;
            }
            var blockSequence = 0;
            foreach (var assignment in item.Blocks)
            {
                assignment.Id ??= Guid.NewGuid();
                existingIds.Add(assignment.Id.Value);
                if (assignment.Block is { } block) Track(block.RepeatPrescription, assignment.Id.Value, "repeatPrescription");
                assignment.Sequence = ++blockSequence;
                var segmentSequence = 0;
                foreach (var segment in assignment.Block?.Segments ?? [])
                {
                    segment.Id ??= Guid.NewGuid();
                    existingIds.Add(segment.Id.Value);
                    Track(segment.Intent, segment.Id.Value, "intent");
                    if (segment.IntervalPrescription is { } interval) Track(interval, segment.Id.Value, "interval");
                    segment.Sequence = ++segmentSequence;
                    var stepSequence = 0;
                    foreach (var step in segment.Steps ?? [])
                    {
                        step.Id ??= Guid.NewGuid();
                        existingIds.Add(step.Id.Value);
                        step.Sequence = ++stepSequence;
                        if (step.Prescription is not { } prescription) continue;
                        Track(prescription, step.Id.Value, "prescription");
                        var overrideIndex = 0;
                        foreach (var equipmentOverride in prescription.EquipmentConfigurationOverrides ?? [])
                            Track(equipmentOverride, step.Id.Value, "equipmentOverrides", overrideIndex++);
                        overrideIndex = 0;
                        foreach (var executionOverride in prescription.ExecutionOverrides ?? [])
                        {
                            var parent = Track(executionOverride, step.Id.Value, "executionOverrides", overrideIndex++);
                            var positionIndex = 0;
                            foreach (var position in executionOverride.ExecutionDetails.PositionExecutions ?? [])
                                Track(position, parent, "positions", positionIndex++);
                        }
                        overrideIndex = 0;
                        foreach (var assistanceOverride in prescription.AssistanceOverrides ?? [])
                        {
                            var parent = Track(assistanceOverride, step.Id.Value, "assistanceOverrides", overrideIndex++);
                            var configurationIndex = 0;
                            foreach (var configuration in assistanceOverride.Configurations ?? [])
                                Track(configuration, parent, "configurations", configurationIndex++);
                        }
                        if (prescription.Partition is not { } partition) continue;
                        var partitionId = Track(partition, step.Id.Value, "partition");
                        var repeatSequence = 0;
                        foreach (var repeat in partition.RepeatDetails ?? [])
                        {
                            Track(repeat, partitionId, "repeats", repeatSequence);
                            repeat.Sequence = ++repeatSequence;
                        }
                        if (partition.Strategy == WorkPartitionStrategy.VariableRepeats) partition.RepeatCount = repeatSequence;
                    }
                }
            }
            item.ElementIdentities = identities;
            item.PendingCorrections = item.PendingCorrections?.Where(issue => issue.ElementId is null || existingIds.Contains(issue.ElementId.Value)).ToList();
        }
        foreach (var removed in elementIds.Keys.Where(element => !present.Contains(element)).ToArray()) elementIds.Remove(removed);
    }

    private static bool AssociatedWith(WorkoutReviewItemDTO item, Guid? elementId, Guid? expected)
    {
        if (elementId == expected) return true;
        var visited = new HashSet<Guid>();
        while (elementId is { } id && visited.Add(id))
        {
            elementId = item.ElementIdentities?.FirstOrDefault(identity => identity.Id == id)?.ParentId;
            if (elementId == expected) return true;
        }
        return false;
    }
    private CancellationToken NewOperation()
    {
        operation?.Cancel();
        operation?.Dispose();
        operation = new CancellationTokenSource();
        return operation.Token;
    }

    private void Cancel()
    {
        operation?.Cancel();
        Dispatcher.Dispatch(new AnalysisCancelled());
    }

    protected override async ValueTask DisposeAsyncCore(bool disposing)
    {
        if (disposing)
        {
            operation?.Cancel();
            operation?.Dispose();
            if (State.Loading.IsLoading) Dispatcher.Dispatch(new AnalysisCancelled());
        }
        await base.DisposeAsyncCore(disposing);
    }
}







