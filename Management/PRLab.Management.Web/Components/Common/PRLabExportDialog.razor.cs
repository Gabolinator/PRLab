using Fluxor;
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
    [Parameter, EditorRequired] public Func<Guid, CancellationToken, object> CreateExportAction { get; set; } = default!;

    [Parameter] public string FormatName { get; set; } = ManagementLabels.Export.SeedJson;
    [Parameter] public string FileExtension { get; set; } = ".json";
    [Parameter] public string ContentType { get; set; } = "application/json";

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

    private void Export()
    {
        if (isLoading || !IsValidFileName)
        {
            return;
        }

        requestId = Guid.NewGuid();
        error = null;
        isLoading = true;
        Dispatcher.Dispatch(CreateExportAction(requestId, lifetime.Token));
    }

    private async Task SaveAsync()
    {
        if (content is null || !IsValidFileName || isLoading)
        {
            return;
        }

        var name = fileName.Trim();
        if (!name.EndsWith(FileExtension, StringComparison.OrdinalIgnoreCase))
        {
            name += FileExtension;
        }

        isLoading = true;
        error = null;
        try
        {
            if (await JS.InvokeAsync<bool>("prlabExport.save", lifetime.Token, name, content, ContentType, FileExtension, FormatName))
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
            error = ManagementLabels.Export.SaveFailed;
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
