using Microsoft.AspNetCore.Components;
using MudBlazor;
using PRLab.Management.Web.Store.Common;
using static PRLab.Management.Web.Store.Common.LoadingState;

namespace PRLab.Management.Web.Components.Common;

public partial class PRLabDataGrid<T>
{
    private CancellationTokenSource? serverRequestCancellation;
    private MudDataGrid<T>? grid;
    private GridData<T> serverData = new() { Items = [] };
    private LoadingState serverLoadingState = Initial();
    private bool hasServerFilters;
    private bool wasServerMode;

    [Inject]
    private ILogger<PRLabDataGrid<T>> Logger { get; set; } = default!;

    [Parameter]
    public IEnumerable<T>? Items { get; set; }

    [Parameter, EditorRequired]
    public RenderFragment Columns { get; set; } = default!;

    [Parameter]
    public LoadingState? LoadingState { get; set; }

    [Parameter]
    public string EmptyMessage { get; set; } = "No items found.";

    [Parameter]
    public string NoMatchingResultsMessage { get; set; } = "No items match the filters.";

    [Parameter]
    public string LoadingMessage { get; set; } = "Loading data…";

    [Parameter]
    public bool Filterable { get; set; } = true;

    [Parameter]
    public bool Dense { get; set; }

    [Parameter]
    public bool ShowPager { get; set; } = true;

    [Parameter]
    public SortMode SortMode { get; set; } = SortMode.Single;

    [Parameter]
    public Func<GridState<T>, CancellationToken, Task<GridData<T>>>? LoadData { get; set; }

    [Parameter]
    public EventCallback<T> OnEdit { get; set; }

    [Parameter]
    public EventCallback<T> OnDelete { get; set; }

    [Parameter]
    public EventCallback<T> OnView { get; set; }

    [Parameter]
    public EventCallback OnRefresh { get; set; }

    [Parameter]
    public EventCallback OnCreate { get; set; }

    private bool IsServerMode => LoadData is not null;
    private LoadingState EffectiveLoadingState => IsServerMode ? serverLoadingState : LoadingState ?? Initial();
    private bool IsBusy => EffectiveLoadingState.IsLoading;
    private bool HasLoaded => IsServerMode ? serverLoadingState.IsLoaded : LoadingState?.IsLoaded ?? true;
    private bool ShouldRenderGrid => IsServerMode || HasLoaded;
    private IEnumerable<T>? GridItems => IsServerMode ? null : Items ?? [];
    private bool HasToolbarActions => OnRefresh.HasDelegate || OnCreate.HasDelegate;
    private bool HasRowActions => OnView.HasDelegate || OnEdit.HasDelegate || OnDelete.HasDelegate;
    private string? DisplayError => EffectiveLoadingState.ErrorMessage;

    private string NoRecordsMessage
    {
        get
        {
            var hasFiltersOrItems = IsServerMode ? hasServerFilters : Items?.Any() == true;
            return hasFiltersOrItems ? NoMatchingResultsMessage : EmptyMessage;
        }
    }

    public void Dispose()
    {
        InvalidateServerRequest();
    }

    protected override void OnParametersSet()
    {
        if (Items is not null && IsServerMode)
        {
            throw new InvalidOperationException("PRLabDataGrid accepts either Items or LoadData.");
        }

        if (LoadingState is not null && IsServerMode)
        {
            throw new InvalidOperationException("PRLabDataGrid manages its own LoadingState when LoadData is supplied.");
        }

        if (wasServerMode && !IsServerMode)
        {
            InvalidateServerRequest();
            serverData = new GridData<T> { Items = [] };
            hasServerFilters = false;
        }

        wasServerMode = IsServerMode;
    }

    private async Task RefreshAsync()
    {
        await OnRefresh.InvokeAsync();

        if (IsServerMode && grid is not null)
        {
            await grid.ReloadServerData();
        }
    }

    private async Task<GridData<T>> LoadServerDataAsync(GridState<T> state)
    {
        using var requestCancellation = new CancellationTokenSource();
        var previousRequest = serverRequestCancellation;
        serverRequestCancellation = requestCancellation;

        var requestId = Guid.NewGuid();
        var ct = requestCancellation.Token;
        var loadData = LoadData!;
        serverLoadingState = Loading(requestId, serverLoadingState.IsLoaded);

        try
        {
            previousRequest?.Cancel();
            await InvokeAsync(StateHasChanged);
            ct.ThrowIfCancellationRequested();
            var result = await loadData(state, ct);
            if (serverLoadingState.IsActiveRequest(requestId) && !ct.IsCancellationRequested)
            {
                serverData = result;
                hasServerFilters = state.FilterDefinitions.Count > 0;
                serverLoadingState = Success(requestId);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            if (serverLoadingState.IsActiveRequest(requestId) && !ct.IsCancellationRequested)
            {
                Logger.LogError(exception, "Unable to load grid data.");
                serverLoadingState = Failure(
                    requestId,
                    "Unable to load data. Try again.",
                    serverLoadingState.IsLoaded);
            }
        }
        finally
        {
            if (ReferenceEquals(serverRequestCancellation, requestCancellation))
            {
                serverRequestCancellation = null;
                await InvokeAsync(StateHasChanged);
            }
        }

        return serverData;
    }

    private void InvalidateServerRequest()
    {
        serverLoadingState = Initial();
        var requestCancellation = serverRequestCancellation;
        serverRequestCancellation = null;
        requestCancellation?.Cancel();
    }
}
