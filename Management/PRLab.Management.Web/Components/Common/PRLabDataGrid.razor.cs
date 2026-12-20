using Microsoft.AspNetCore.Components;
using MudBlazor;
using PRLab.Common.Formatting;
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
    private HashSet<T> selectedItems = [];
    private HashSet<T> gridSelectedItems = [];
    private T[] previousClientItems = [];
    private (Guid Id, string? Column, string? Operator, object? Value)[] filterCriteria = [];
    private bool isExporting;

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

    [Parameter]
    public bool Selectable { get; set; }

    [Parameter]
    public IEqualityComparer<T> SelectionComparer { get; set; } = EqualityComparer<T>.Default;

    [Parameter]
    public EventCallback<IReadOnlyCollection<T>> OnSelectionChanged { get; set; }

    [Parameter]
    public EventCallback<IReadOnlyCollection<T>> OnExport { get; set; }

    private bool IsServerMode => LoadData is not null;
    private LoadingState EffectiveLoadingState => IsServerMode ? serverLoadingState : LoadingState ?? Initial();
    private bool IsBusy => EffectiveLoadingState.IsLoading;
    private bool HasLoaded => IsServerMode ? serverLoadingState.IsLoaded : LoadingState?.IsLoaded ?? true;
    private bool ShouldRenderGrid => IsServerMode || HasLoaded;
    private IEnumerable<T>? GridItems => IsServerMode ? null : Items ?? [];
    private bool HasSearchFields => SearchFields.Count > 0;
    private bool HasToolbarActions => OnRefresh.HasDelegate || HasExport || OnCreate.HasDelegate;
    private bool HasRowActions => OnView.HasDelegate || OnEdit.HasDelegate || OnDelete.HasDelegate;
    private bool HasSelection => selectedItems.Count > 0;
    private bool HasExport => Selectable && OnExport.HasDelegate;
    private bool CanExport => HasExport && HasSelection && !IsBusy && !isExporting;
    private string ExportLabel => HasSelection
        ? $"{ManagementLabels.Actions.Export} ({selectedItems.Count})"
        : ManagementLabels.Actions.Export;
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

    protected override async Task OnParametersSetAsync()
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

        var modeChanged = wasServerMode != IsServerMode;
        if (wasServerMode && !IsServerMode)
        {
            InvalidateServerRequest();
            serverData = new GridData<T> { Items = [] };
            hasServerFilters = false;
        }

        if (modeChanged)
        {
            filterCriteria = [];
        }

        wasServerMode = IsServerMode;
        var clientItems = Selectable && !IsServerMode ? Items?.ToArray() ?? [] : [];
        var sourceChanged = previousClientItems.Length != clientItems.Length ||
            previousClientItems.Zip(clientItems).Any(items => !SameItem(items.First, items.Second));
        previousClientItems = clientItems;

        if (!Selectable || modeChanged || sourceChanged || (!IsServerMode && IsBusy) ||
            !ReferenceEquals(selectedItems.Comparer, SelectionComparer))
        {
            await ClearSelectionAsync();
        }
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
        var normalized = StringNormalization.NormalizeOptionalText(value);
        if (normalizedSearchText == normalized)
        {
            return;
        }

        normalizedSearchText = normalized;
        await ClearSelectionAsync();
        if (normalizedSearchText != normalized || grid is null || !ShouldRenderGrid)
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
        await ClearSelectionAsync();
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
            await ObserveFilterChangesAsync(state.FilterDefinitions);
            await InvokeAsync(StateHasChanged);
            ct.ThrowIfCancellationRequested();
            var result = await loadData(query, ct);
            if (serverLoadingState.IsActiveRequest(requestId) && !ct.IsCancellationRequested)
            {
                serverData = result;
                hasServerFilters = state.FilterDefinitions.Count > 0;
                serverLoadingState = Success(requestId);
                await UpdateSelectedServerItemsAsync(result.Items);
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

    private static bool SameItem(T first, T second) => typeof(T).IsValueType
        ? EqualityComparer<T>.Default.Equals(first, second)
        : ReferenceEquals(first, second);

    private IReadOnlyCollection<T> GetApplicableSelectionItems() =>
        (IsServerMode ? serverData.Items : grid?.FilteredItems ?? Items ?? []).ToArray();

    private IReadOnlyCollection<T> SelectionSnapshot() => Array.AsReadOnly(selectedItems.ToArray());

    private async Task SelectionChangedAsync(HashSet<T> items)
    {
        if (Selectable)
        {
            await UpdateSelectionAsync(items);
        }
    }

    private async Task ToggleApplicableSelectionAsync(bool selectAll)
    {
        if (!Selectable || IsBusy)
        {
            return;
        }

        var items = GetApplicableSelectionItems();
        var updated = new HashSet<T>(selectedItems, SelectionComparer);
        if (selectAll)
        {
            updated.UnionWith(items);
        }
        else
        {
            updated.ExceptWith(items);
        }

        await UpdateSelectionAsync(updated);
    }

    private Task<bool> ClearSelectionAsync() => UpdateSelectionAsync([]);

    private async Task<bool> UpdateSelectionAsync(IEnumerable<T> items)
    {
        var updated = new HashSet<T>(items, SelectionComparer);
        var changed = selectedItems.Count != updated.Count || updated.Any(item =>
            !selectedItems.TryGetValue(item, out var previous) || !SameItem(previous, item));

        if (!changed && ReferenceEquals(selectedItems.Comparer, SelectionComparer))
        {
            return false;
        }

        selectedItems = updated;
        gridSelectedItems = new HashSet<T>(updated, SelectionComparer);
        if (changed && OnSelectionChanged.HasDelegate)
        {
            await OnSelectionChanged.InvokeAsync(SelectionSnapshot());
        }

        return changed;
    }

    private async Task ObserveClientFiltersAsync()
    {
        if (!IsServerMode && grid is not null && await ObserveFilterChangesAsync(grid.FilterDefinitions))
        {
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task<bool> ObserveFilterChangesAsync(IEnumerable<IFilterDefinition<T>> filters)
    {
        var criteria = filters
            .Where(filter => filter.Value is not null || filter.Operator is FilterOperator.String.Empty or FilterOperator.String.NotEmpty)
            .Select(filter => (filter.Id, filter.Column?.PropertyName, filter.Operator, filter.Value))
            .ToArray();

        if (filterCriteria.SequenceEqual(criteria))
        {
            return false;
        }

        filterCriteria = criteria;
        return await ClearSelectionAsync();
    }

    private async Task UpdateSelectedServerItemsAsync(IEnumerable<T> items)
    {
        if (!HasSelection)
        {
            return;
        }

        var updated = new HashSet<T>(selectedItems, SelectionComparer);
        foreach (var item in items)
        {
            if (updated.Remove(item))
            {
                updated.Add(item);
            }
        }

        await UpdateSelectionAsync(updated);
    }

    private async Task ExportAsync()
    {
        if (!CanExport)
        {
            return;
        }

        isExporting = true;
        try
        {
            await OnExport.InvokeAsync(SelectionSnapshot());
        }
        finally
        {
            isExporting = false;
        }
    }
}
