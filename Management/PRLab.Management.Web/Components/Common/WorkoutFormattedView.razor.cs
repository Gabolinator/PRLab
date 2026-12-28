using System.Text.Json;
using Fluxor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Workout;

namespace PRLab.Management.Web.Components.Common;

public partial class WorkoutFormattedView : IDisposable
{
    private const string Structured = "structured";

    [Inject] private IDispatcher Dispatcher { get; set; } = default!;
    [Inject] private IActionSubscriber Subscriber { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;

    [Parameter, EditorRequired] public RenderFragment ChildContent { get; set; } = default!;
    [Parameter] public Guid? WorkoutId { get; set; }
    [Parameter] public WorkoutReviewItemDTO? ReviewWorkout { get; set; }
    [Parameter] public Func<WorkoutDraftDTO>? CreateDraft { get; set; }
    [Parameter] public string? ContentVersion { get; set; }
    [Parameter] public bool Disabled { get; set; }

    private readonly CancellationTokenSource lifetime = new();
    private CancellationTokenSource? operation;
    private IReadOnlyCollection<ExportFormatCapability> formats = [];
    private string view = Structured;
    private string? content;
    private string? error;
    private string? formatError;
    private bool loading;
    private bool loadingFormats;
    private bool disposed;
    private Guid formatRequestId;
    private Guid requestId;
    private (Guid? WorkoutId, Guid? ReviewId, bool IsDraft, string? Version) source;
    private ExportFormatCapability? SelectedFormat => formats.FirstOrDefault(format => format.Id == view);

    protected override void OnInitialized()
    {
        Subscriber.SubscribeToAction<ExportFormatsLoaded>(this, action => _ = InvokeAsync(() =>
        {
            if (disposed || action.RequestId != formatRequestId) return;
            formats = action.Formats.Where(format => format.EntityTypes.Contains(EntityType.Workout) &&
                format.ContentType is "text/plain" or "text/markdown").ToArray();
            loadingFormats = false;
            if (formats.Count == 0) formatError = "No readable workout formats are available.";
            StateHasChanged();
        }));
        Subscriber.SubscribeToAction<DatasetExportFailureAction>(this, action => _ = InvokeAsync(() =>
        {
            if (disposed || action.RequestId != formatRequestId) return;
            loadingFormats = false;
            formatError = action.Error.Message;
            StateHasChanged();
        }));
        Subscriber.SubscribeToAction<WorkoutViewFormatted>(this, action => _ = InvokeAsync(() =>
        {
            if (disposed || action.RequestId != requestId) return;
            content = action.Content;
            loading = false;
            StateHasChanged();
        }));
        Subscriber.SubscribeToAction<WorkoutViewFormattingFailed>(this, action => _ = InvokeAsync(() =>
        {
            if (disposed || action.RequestId != requestId) return;
            error = string.Join(" ", new[] { action.Error.Message }.Concat(action.Error.ValidationErrors.Values.SelectMany(messages => messages)).Distinct());
            loading = false;
            StateHasChanged();
        }));
        LoadFormats();
    }

    protected override void OnParametersSet()
    {
        var updatedSource = (WorkoutId, ReviewWorkout?.Id, CreateDraft is not null, ContentVersion);
        if (source == updatedSource) return;
        source = updatedSource;
        Invalidate();
        if (view != Structured) RequestFormat();
    }

    private void LoadFormats()
    {
        formatError = null;
        loadingFormats = true;
        formatRequestId = Guid.NewGuid();
        Dispatcher.Dispatch(new LoadExportFormats(formatRequestId, lifetime.Token));
    }

    private void ChangeView(string value)
    {
        if (view == value) return;
        view = value;
        Invalidate();
        if (view != Structured) RequestFormat();
    }

    private void RequestFormat()
    {
        Invalidate();
        if (SelectedFormat is null || (WorkoutId is null && ReviewWorkout is null && CreateDraft is null))
        {
            error = "Choose an available workout and view format.";
            return;
        }

        WorkoutReviewItemDTO? snapshot;
        WorkoutDraftDTO? draft;
        try
        {
            // The editor uses mutable DTOs. Send a snapshot of precisely the current review.
            snapshot = ReviewWorkout is null ? null :
                JsonSerializer.Deserialize<WorkoutReviewItemDTO>(JsonSerializer.Serialize(ReviewWorkout));
            draft = CreateDraft?.Invoke();
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            error = "The workout contains a value that cannot be formatted. Correct it in Structured view and try again.";
            return;
        }

        operation = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        requestId = Guid.NewGuid();
        loading = true;
        Dispatcher.Dispatch(new FormatWorkoutViewRequested(requestId, WorkoutId, snapshot, view, operation.Token, draft));
    }

    private void Cancel()
    {
        Invalidate();
        error = "Formatting cancelled.";
    }

    private void Invalidate()
    {
        requestId = Guid.Empty;
        operation?.Cancel();
        operation?.Dispose();
        operation = null;
        content = null;
        error = null;
        loading = false;
    }

    private async Task CopyAsync()
    {
        if (content is null) return;
        try
        {
            await JS.InvokeVoidAsync("navigator.clipboard.writeText", lifetime.Token, content);
            Snackbar.Add("Workout text copied.", Severity.Success);
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        catch (JSException)
        {
            Snackbar.Add("Unable to copy workout text. Select and copy the displayed text instead.", Severity.Error);
        }
    }

    public void Dispose()
    {
        disposed = true;
        Invalidate();
        lifetime.Cancel();
        lifetime.Dispose();
        Subscriber.UnsubscribeFromAllActions(this);
    }
}
