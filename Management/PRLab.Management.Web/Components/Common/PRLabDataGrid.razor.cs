using Microsoft.AspNetCore.Components;
using MudBlazor;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Models.DataGrid;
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
    private string? searchText;
    private string? normalizedSearchText;

    [Inject]
    private ILogger<PRLabDataGrid<T>> Logger { get; set; } = default!;

    [Parameter]
    public IEnumerable<T>? Items { get; set; }

    [Parameter, EditorRequired]
    public RenderFragment Columns { get; set; } = default!;

    [Parameter]
    public LoadingState? LoadingState { get; set; }

    [Parameter]
    public string EmptyMessage { get; set; } = ManagementLabels.Messages.Empty;

    [Parameter]
    public string NoMatchingResultsMessage { get; set; } = ManagementLabels.Messages.NoMatchingResults;

    [Parameter]
    public string LoadingMessage { get; set; } = ManagementLabels.Messages.Loading;

    [Parameter]
    public bool Filterable { get; set; } = true;

    [Parameter]
    public bool Dense { get; set; }

    [Parameter]
    public bool ShowPager { get; set; } = true;

    [Parameter]
    public SortMode SortMode { get; set; } = SortMode.Single;

    [Parameter]
    public IReadOnlyList<GridSearchField<T>> SearchFields { get; set; } = [];

    [Parameter]
    public string SearchPlaceholder { get; set; } = ManagementLabels.Messages.SearchPlaceholder;

    [Parameter]
    public int SearchDebounceInterval { get; set; } = 300;

    [Parameter]
    public Func<GridQuery<T>, CancellationToken, Task<GridData<T>>>? LoadData { get; set; }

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
    private bool HasSearchFields => SearchFields.Count > 0;
    private bool HasToolbarActions => OnRefresh.HasDelegate || OnCreate.HasDelegate;
    private bool HasRowActions => OnView.HasDelegate || OnEdit.HasDelegate || OnDelete.HasDelegate;
    private string? DisplayError => EffectiveLoadingState.ErrorMessage;

    private Func<T, bool>? QuickFilter => !IsServerMode && HasSearchFields && normalizedSearchText is { } text
        ? item => MatchesSearch(item, text)
        : null;

    private string NoRecordsMessage
    {
        get
        {
            var hasColumnFilters = IsServerMode ? hasServerFilters : grid?.FilterDefinitions.Count > 0;
            return normalizedSearchText is not null || hasColumnFilters ? NoMatchingResultsMessage : EmptyMessage;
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

        ValidateSearchFields();
        if (!HasSearchFields)
        {
            searchText = null;
            normalizedSearchText = null;
        }

        if (wasServerMode && !IsServerMode)
        {
            InvalidateServerRequest();
            serverData = new GridData<T> { Items = [] };
            hasServerFilters = false;
        }

        wasServerMode = IsServerMode;
    }

    private void ValidateSearchFields()
    {
        if (SearchFields.Any(field => string.IsNullOrWhiteSpace(field.Key)))
        {
            throw new InvalidOperationException("Grid search field keys must not be empty.");
        }

        if (SearchFields.Select(field => field.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count() != SearchFields.Count)
        {
            throw new InvalidOperationException("Grid search field keys must be unique.");
        }

        if (!IsServerMode && SearchFields.Any(field => field.ValuesSelector is null))
        {
            throw new InvalidOperationException("Client-side grid search fields require a ValuesSelector.");
        }
    }

    private bool MatchesSearch(T item, string text)
    {
        if (item is null)
        {
            return false;
        }

        return SearchFields.Any(field => field.ValuesSelector!(item)?.Any(value =>
            value?.Contains(text, StringComparison.OrdinalIgnoreCase) == true) == true);
    }

    private async Task SearchChangedAsync(string? value)
    {
        searchText = value;
        var normalized = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        if (normalizedSearchText == normalized)
        {
            return;
        }

        normalizedSearchText = normalized;
        if (grid is null || !ShouldRenderGrid)
        {
            return;
        }

        if (grid.CurrentPage != 0)
        {
            grid.NavigateTo(Page.First);
        }
        else if (IsServerMode)
        {
            await grid.ReloadServerData();
        }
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
        var query = new GridQuery<T>(state, normalizedSearchText, SearchFields.Select(field => field.Key).ToArray());
        serverLoadingState = Loading(requestId, serverLoadingState.IsLoaded);

        try
        {
            previousRequest?.Cancel();
            await InvokeAsync(StateHasChanged);
            ct.ThrowIfCancellationRequested();
            var result = await loadData(query, ct);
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
                    ManagementLabels.Messages.LoadingFailed,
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
