using System.IO.Compression;
using Fluxor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Common.Import;
using PRLab.Management.Web.Models.Export;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Components.Pages.Export;

public partial class ExportPage
{
    [Inject] private IDispatcher Dispatcher { get; set; } = default!;
    [Inject] private IActionSubscriber Subscriber { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private IAppLogger Logger { get; set; } = default!;
    [Inject] private IManagementUsersClient UsersClient { get; set; } = default!;

    private readonly string directoryKey = Guid.NewGuid().ToString();
    private CancellationTokenSource? operation;
    private Guid requestId;
    private TaskCompletionSource<object>? pending;
    private IReadOnlyCollection<ExportFormatCapability> formats = [];
    private ExportFormatCapability? format;
    private IReadOnlyCollection<UserGetDTO> owners = [];
    private DatasetExportItem[] items = [];
    private bool busy;
    private bool directoryChosen;
    private string destination = ManagementTexts.Export.ZipDownload;
    private string? error;

    private IEnumerable<DatasetExportItem> Selected => items.Where(item => item.Selected);
    private bool HasPreview => Selected.Any() && Selected.All(item => item.Count.HasValue);
    private bool CanPreview => !busy && Selected.Any() && Selected.All(item => item.ValidOwner);
    private bool CanExport => CanPreview && HasPreview && ValidNames;
    private bool ValidNames => format is not null &&
        ExportFilename.AreUniqueAndValid(Selected.Select(item => item.FileName), format.Extension);

    protected override async Task OnInitializedAsync()
    {
        Subscriber.SubscribeToAction<ExportFormatsLoaded>(this, action => Complete(action.RequestId, action));
        Subscriber.SubscribeToAction<DatasetCountLoaded>(this, action => Complete(action.RequestId, action));
        Subscriber.SubscribeToAction<ExportFileSuccessAction>(this, action => Complete(action.RequestId, action));
        Subscriber.SubscribeToAction<DatasetExportFailureAction>(this, action => Complete(action.RequestId, action));
        await RunAsync(async ct =>
        {
            var response = await RequestAsync(id => new LoadExportFormats(id, ct), ct);
            formats = ((ExportFormatsLoaded)response).Formats;
            ChangeFormat(formats.FirstOrDefault()?.Id);
            if (items.Any(item => item.SupportsFilters))
            {
                await LoadOwnersAsync(ct);
            }
        });
    }

    private async Task LoadOwnersAsync(CancellationToken ct)
    {
        try
        {
            owners = (await UsersClient.ListUsersAsync(ct)).OrderBy(user => user.Name).ToArray();
        }
        catch (ApiException exception)
        {
            Logger.LogError(nameof(ExportPage), exception.ToString());
        }
    }

    private void ChangeFormat(string? id)
    {
        format = formats.FirstOrDefault(item => item.Id == id);
        items = format is null ? [] : ImportTargets.All.Where(target => format.EntityTypes.Contains(target.EntityType))
            .Select(target => new DatasetExportItem(target, format)).ToArray();
    }

    private void InvalidatePreview()
    {
        foreach (var item in items)
        {
            item.Count = null;
            item.Result = null;
        }
    }

    private Task PreviewAsync() => RunAsync(async ct =>
    {
        InvalidatePreview();
        foreach (var item in Selected)
        {
            var response = await RequestAsync(id => new DatasetExportRequested(id, item.Request(format!.Id), true, ct), ct);
            item.Count = ((DatasetCountLoaded)response).Count;
        }
    });

    private Task ChooseDirectoryAsync() => RunAsync(async ct =>
    {
        var name = await JS.InvokeAsync<string?>("prlabExport.chooseDirectory", ct, directoryKey);
        if (name is not null)
        {
            directoryChosen = name.Length > 0;
            destination = directoryChosen ? name : ManagementTexts.Export.ZipDownload;
        }
    });

    private Task ExportAsync() => RunAsync(async ct =>
    {
        var files = new List<(DatasetExportItem Item, string Name, byte[] Content)>();
        foreach (var item in Selected)
        {
            item.Result = null;
            try
            {
                var response = await RequestAsync(id => new DatasetExportRequested(id, item.Request(format!.Id), false, ct), ct);
                files.Add((item, ExportFilename.Normalize(item.FileName, format!.Extension)!, ((ExportFileSuccessAction)response).Content));
                item.Result = "Prepared";
            }
            catch (InvalidOperationException exception)
            {
                item.Result = exception.Message;
            }
        }

        if (directoryChosen)
        {
            foreach (var file in files)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var saved = await JS.InvokeAsync<bool>("prlabExport.saveToDirectory", ct, directoryKey, file.Name, file.Content, format!.ContentType);
                    file.Item.Result = saved ? "Saved" : "Skipped";
                }
                catch (JSException exception)
                {
                    Logger.LogError(nameof(ExportPage), exception.ToString());
                    file.Item.Result = ManagementTexts.Export.SaveFailed;
                }
            }
        }
        else if (files.Count > 0)
        {
            var archive = await ExportArchive.CreateAsync(files.Select(file => (file.Name, file.Content)), ct);
            await JS.InvokeVoidAsync("prlabExport.download", ct, "export.zip", archive, "application/zip");
            foreach (var file in files) file.Item.Result = "Included in ZIP download";
        }
    });

    private async Task<object> RequestAsync(Func<Guid, object> create, CancellationToken ct)
    {
        requestId = Guid.NewGuid();
        pending = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);
        Dispatcher.Dispatch(create(requestId));
        var response = await pending.Task.WaitAsync(ct);
        return response is DatasetExportFailureAction failure
            ? throw new InvalidOperationException(failure.Error.Message)
            : response;
    }

    private void Complete(Guid id, object response)
    {
        if (id == requestId) pending?.TrySetResult(response);
    }

    private async Task RunAsync(Func<CancellationToken, Task> action)
    {
        if (busy) return;
        using var cancellation = new CancellationTokenSource();
        operation = cancellation;
        busy = true;
        error = null;
        try
        {
            await action(cancellation.Token);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            error = "Export operation cancelled.";
        }
        catch (InvalidOperationException exception)
        {
            error = exception.Message;
        }
        catch (Exception exception)
        {
            Logger.LogError(nameof(ExportPage), exception.ToString());
            error = ManagementTexts.Export.SaveFailed;
        }
        finally
        {
            busy = false;
            operation = null;
        }
    }

    private void Cancel() => operation?.Cancel();

    public void Dispose()
    {
        Cancel();
        Subscriber.UnsubscribeFromAllActions(this);
        if (directoryChosen)
        {
            _ = ReleaseDirectoryAsync();
        }
    }

    private async Task ReleaseDirectoryAsync()
    {
        try
        {
            await JS.InvokeVoidAsync("prlabExport.releaseDirectory", directoryKey);
        }
        catch (JSDisconnectedException)
        {
        }
    }
}



