using Fluxor;
using PRLab.ApiClient.Management;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Components.Common;

public partial class PRLabExportDialog : IDisposable
{
    [CascadingParameter] private IMudDialogInstance Dialog { get; set; } = default!;
    [Inject] private IDispatcher Dispatcher { get; set; } = default!;
    [Inject] private IActionSubscriber ActionSubscriber { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private IAppLogger Logger { get; set; } = default!;

    [Parameter] public int SelectedCount { get; set; }
    [Parameter, EditorRequired] public string DefaultFileName { get; set; } = string.Empty;
    [Parameter, EditorRequired] public Func<Guid, CancellationToken, string?, object> CreateExportAction { get; set; } = default!;

    [Parameter] public string FormatName { get; set; } = ManagementTexts.Export.ImportJson;
    [Parameter] public string FileExtension { get; set; } = ".json";
    [Parameter] public string ContentType { get; set; } = "application/json";

    [Parameter] public EntityType? EntityType { get; set; }

    private IReadOnlyCollection<ExportFormatCapability> formats = [];
    private ExportFormatCapability? selectedFormat;
    private Guid formatRequestId;
    private bool loadingFormats;
    private string ActiveFormatName => selectedFormat?.DisplayName ?? FormatName;
    private string ActiveExtension => selectedFormat?.Extension ?? FileExtension;
    private string ActiveContentType => selectedFormat?.ContentType ?? ContentType;

    private readonly CancellationTokenSource lifetime = new();
    private Guid requestId;
    private string fileName = string.Empty;
    private byte[]? content;
    private string? error;
    private bool isLoading;
    private bool disposed;

    private bool IsValidFileName => !string.IsNullOrWhiteSpace(fileName)
        && fileName.Trim().IndexOfAny(['/', '\\', ':', '*', '?', '"', '<', '>', '|']) < 0
        && !fileName.Any(char.IsControl)
        && fileName.Trim() is not "." and not "..";

    protected override void OnInitialized()
    {
        fileName = DefaultFileName;
        if (EntityType == PRLab.ApiClient.Management.EntityType.Workout)
        {
            formatRequestId = Guid.NewGuid();
            loadingFormats = true;
            ActionSubscriber.SubscribeToAction<ExportFormatsLoaded>(this, action => _ = InvokeAsync(() =>
            {
                if (disposed || action.RequestId != formatRequestId) return;
                formats = action.Formats.Where(format => format.EntityTypes.Contains(EntityType.Value)).ToArray();
                selectedFormat = formats.FirstOrDefault(format => format.Id == "import-json") ?? formats.FirstOrDefault();
                loadingFormats = false;
                StateHasChanged();
            }));
            ActionSubscriber.SubscribeToAction<DatasetExportFailureAction>(this, action => _ = InvokeAsync(() =>
            {
                if (disposed || action.RequestId != formatRequestId) return;
                loadingFormats = false;
                error = action.Error.Message;
                StateHasChanged();
            }));
            Dispatcher.Dispatch(new LoadExportFormats(formatRequestId, lifetime.Token));
        }
        ActionSubscriber.SubscribeToAction<ExportFileSuccessAction>(this, action => _ = InvokeAsync(() =>
        {
            if (disposed || action.RequestId != requestId)
            {
                return;
            }

            content = action.Content;
            isLoading = false;
            StateHasChanged();
        }));
        ActionSubscriber.SubscribeToAction<ExportFileFailureAction>(this, action => _ = InvokeAsync(() =>
        {
            if (disposed || action.RequestId != requestId)
            {
                return;
            }

            error = action.Error.Message;
            isLoading = false;
            StateHasChanged();
        }));
    }

    private void ChangeFormat(string? id)
    {
        var previousExtension = selectedFormat?.Extension ?? ".import.json";
        selectedFormat = formats.FirstOrDefault(format => format.Id == id);
        if (fileName.EndsWith(previousExtension, StringComparison.OrdinalIgnoreCase))
        {
            fileName = fileName[..^previousExtension.Length] + ActiveExtension;
        }

        content = null;
        error = null;
    }
    private void Export()
    {
        if (isLoading || loadingFormats || !IsValidFileName)
        {
            return;
        }

        requestId = Guid.NewGuid();
        error = null;
        isLoading = true;
        Dispatcher.Dispatch(CreateExportAction(requestId, lifetime.Token, selectedFormat?.Id));
    }

    private async Task SaveAsync()
    {
        if (content is null || !IsValidFileName || isLoading)
        {
            return;
        }

        var name = fileName.Trim();
        if (!name.EndsWith(ActiveExtension, StringComparison.OrdinalIgnoreCase))
        {
            name += ActiveExtension;
        }

        isLoading = true;
        error = null;
        try
        {
            if (await JS.InvokeAsync<bool>("prlabExport.save", lifetime.Token, name, content, ActiveContentType, ActiveExtension, ActiveFormatName))
            {
                Dialog.Close(DialogResult.Ok(true));
            }
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            Logger.LogError(nameof(PRLabExportDialog), exception.ToString());
            error = ManagementTexts.Export.SaveFailed;
        }
        finally
        {
            isLoading = false;
        }
    }

    private void Cancel()
    {
        lifetime.Cancel();
        Dialog.Cancel();
    }

    public void Dispose()
    {
        disposed = true;
        lifetime.Cancel();
        lifetime.Dispose();
        ActionSubscriber.UnsubscribeFromAllActions(this);
    }
}
