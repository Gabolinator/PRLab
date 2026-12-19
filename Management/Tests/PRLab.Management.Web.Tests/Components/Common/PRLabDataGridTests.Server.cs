using System.Threading.Channels;
using Bunit;
using FluentAssertions;
using MudBlazor;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Models.DataGrid;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Tests.Components.Common;

public sealed partial class PRLabDataGridTests
{
    [Fact]
    public async Task LoadData_WhenInitiallySuccessful_ShouldReceiveGridStateAndDisplayItems()
    {
        var probe = new ServerProbe();
        var cut = RenderServerGrid(probe);
        var request = await probe.NextAsync();

        request.State.Page.Should().Be(0);
        request.State.PageSize.Should().Be(10);
        request.State.SortDefinitions.Should().BeEmpty();
        request.State.FilterDefinitions.Should().BeEmpty();
        request.Query.SearchText.Should().BeNull();
        request.Query.SearchFields.Should().BeEmpty();
        request.Token.CanBeCanceled.Should().BeTrue();
        cut.Markup.Should().NotContain("No items found.");

        request.Complete([new("Server item")], 23);

        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Server item"));
        cut.Markup.Should().Contain("23");
    }

    [Fact]
    public async Task LoadData_WhenServerReturnsEmptyCollection_ShouldDisplayEmptyMessage()
    {
        var probe = new ServerProbe();
        var cut = RenderServerGrid(probe);

        (await probe.NextAsync()).Complete([]);

        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("No items found."));
        cut.Markup.Should().NotContain("No items match the filters.");
    }

    [Fact]
    public async Task LoadData_WhenServerFilterReturnsNoItems_ShouldDisplayNoMatchingResultsMessage()
    {
        var probe = new ServerProbe();
        var cut = RenderServerGrid(probe);
        (await probe.NextAsync()).Complete([new("Initial item")]);
        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Initial item"));
        var grid = cut.FindComponent<MudDataGrid<GridRow>>();

        var filtering = cut.InvokeAsync(() => grid.Instance.AddFilterAsync(CreateFilter(cut, "Missing")));
        (await probe.NextAsync()).Complete([]);
        await filtering;

        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("No items match the filters."));
        cut.Markup.Should().NotContain("No items found.");
    }

    [Fact]
    public async Task LoadData_WhenPageSortAndFilterChange_ShouldForwardNativeGridState()
    {
        var probe = new ServerProbe();
        var cut = RenderServerGrid(probe);
        (await probe.NextAsync()).Complete([new("First")], 25);
        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("First"));
        var grid = cut.FindComponent<MudDataGrid<GridRow>>();

        var paging = cut.Find("button[aria-label='Next page']").ClickAsync();
        var pageRequest = await probe.NextAsync();
        pageRequest.State.Page.Should().Be(1);
        pageRequest.Complete([new("Second")], 25);
        await paging;

        var sorting = cut.InvokeAsync(() => grid.Instance.SetSortAsync(nameof(GridRow.Name), SortDirection.Descending, item => item.Name));
        var sortRequest = await probe.NextAsync();
        sortRequest.State.SortDefinitions.Should().ContainSingle().Which.Descending.Should().BeTrue();
        sortRequest.Complete([new("Sorted")], 25);
        await sorting;

        var filtering = cut.InvokeAsync(() => grid.Instance.AddFilterAsync(CreateFilter(cut, "Filtered")));
        var filterRequest = await probe.NextAsync();
        filterRequest.State.FilterDefinitions.Should().ContainSingle().Which.Value.Should().Be("Filtered");
        filterRequest.Complete([new("Filtered")], 1);
        await filtering;

        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Filtered"));
    }

    [Fact]
    public async Task LoadData_WhenFirstRequestFails_ShouldDisplayErrorWithoutEmptyState()
    {
        var probe = new ServerProbe();
        var cut = RenderServerGrid(probe);
        var request = await probe.NextAsync();

        request.Fail();

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Unable to load data. Try again."));
        cut.Markup.Should().NotContain("No items found.");
    }

    [Fact]
    public async Task LoadData_WhenRefreshFails_ShouldRetainPreviousDataAndPermitRetry()
    {
        var probe = new ServerProbe();
        var refreshCount = 0;
        var cut = RenderServerGrid(probe, parameters => parameters.Add(component => component.OnRefresh, () => refreshCount++));
        (await probe.NextAsync()).Complete([new("Previous item")]);
        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Previous item"));

        var refresh = cut.FindAll("button").Single(button => button.TextContent.Trim() == "Refresh").ClickAsync();
        var request = await probe.NextAsync();
        RowNames(cut).Should().Equal("Previous item");
        request.Fail();
        await refresh;

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Unable to load data. Try again."));
        RowNames(cut).Should().Equal("Previous item");
        refreshCount.Should().Be(1);

        var retry = cut.FindAll("button").Single(button => button.TextContent.Trim() == "Refresh").ClickAsync();
        (await probe.NextAsync()).Complete([new("Updated item")]);
        await retry;
        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Updated item"));
        cut.Markup.Should().NotContain("Unable to load data. Try again.");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LoadData_WhenPreviousRequestCompletesLate_ShouldPreserveLatestResult(bool failPreviousRequest)
    {
        var probe = new ServerProbe(honorCancellation: false);
        var cut = RenderServerGrid(probe);
        (await probe.NextAsync()).Complete([new("Initial item")]);
        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Initial item"));
        var grid = cut.FindComponent<MudDataGrid<GridRow>>();

        var firstLoad = cut.InvokeAsync(() => grid.Instance.ReloadServerData());
        var first = await probe.NextAsync();
        var secondLoad = cut.InvokeAsync(() => grid.Instance.ReloadServerData());
        var second = await probe.NextAsync();
        first.Token.IsCancellationRequested.Should().BeTrue();
        second.Complete([new("Latest item")]);
        await secondLoad;

        if (failPreviousRequest)
        {
            first.Fail();
        }
        else
        {
            first.Complete([new("Outdated item")]);
        }
        await firstLoad;

        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Latest item"));
        cut.Markup.Should().NotContain("Unable to load data. Try again.");
    }

    [Fact]
    public async Task LoadData_WhenPreviousRequestIsCancelled_ShouldNotDisplayLoadingError()
    {
        var probe = new ServerProbe();
        var cut = RenderServerGrid(probe);
        (await probe.NextAsync()).Complete([new("Initial item")]);
        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Initial item"));
        var grid = cut.FindComponent<MudDataGrid<GridRow>>();

        var firstLoad = cut.InvokeAsync(() => grid.Instance.ReloadServerData());
        var first = await probe.NextAsync();
        var secondLoad = cut.InvokeAsync(() => grid.Instance.ReloadServerData());
        var second = await probe.NextAsync();
        await firstLoad;

        first.Token.IsCancellationRequested.Should().BeTrue();
        cut.Markup.Should().NotContain("Unable to load data. Try again.");
        second.Complete([new("Latest item")]);
        await secondLoad;
        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Latest item"));
    }

    [Fact]
    public async Task Dispose_WhenServerRequestIsPending_ShouldCancelRequest()
    {
        var probe = new ServerProbe();
        RenderServerGrid(probe);
        var request = await probe.NextAsync();

        await DisposeComponentsAsync();

        request.Token.IsCancellationRequested.Should().BeTrue();
    }

    [Fact]
    public async Task Render_WhenSwitchingToClientMode_ShouldCancelPendingServerRequestAndDisplayClientItems()
    {
        var probe = new ServerProbe(honorCancellation: false);
        var cut = RenderServerGrid(probe);
        (await probe.NextAsync()).Complete([new("Initial server item")]);
        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Initial server item"));
        var grid = cut.FindComponent<MudDataGrid<GridRow>>();
        var reload = cut.InvokeAsync(() => grid.Instance.ReloadServerData());
        var request = await probe.NextAsync();

        cut.Render(parameters => parameters
            .Add(component => component.LoadData, (Func<GridQuery<GridRow>, CancellationToken, Task<GridData<GridRow>>>?)null)
            .Add(component => component.Items, new[] { new GridRow("Client item") }));
        request.Token.IsCancellationRequested.Should().BeTrue();
        request.Complete([new("Outdated server item")]);
        await reload;

        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Client item"));
        cut.Markup.Should().NotContain("Unable to load data. Try again.");
    }

    [Fact]
    public void Render_WhenItemsAndLoadDataAreProvided_ShouldRejectConfiguration()
    {
        var probe = new ServerProbe();

        var action = () => RenderGrid([new("Client item")], parameters => parameters.Add(component => component.LoadData, probe.LoadAsync));

        action.Should().Throw<InvalidOperationException>().WithMessage("*either Items or LoadData*");
    }

    [Fact]
    public void Render_WhenExternalLoadingStateAndLoadDataAreProvided_ShouldRejectConfiguration()
    {
        var probe = new ServerProbe();

        var action = () => RenderServerGrid(probe, parameters => parameters.Add(component => component.LoadingState, LoadingState.Initial()));

        action.Should().Throw<InvalidOperationException>().WithMessage("*manages its own LoadingState*");
    }

    private IRenderedComponent<PRLabDataGrid<GridRow>> RenderServerGrid(
        ServerProbe probe,
        Action<ComponentParameterCollectionBuilder<PRLabDataGrid<GridRow>>>? configure = null) =>
        RenderGrid(null, parameters =>
        {
            parameters.Add(component => component.LoadData, probe.LoadAsync);
            configure?.Invoke(parameters);
        });

    private sealed class ServerProbe(bool honorCancellation = true)
    {
        private readonly Channel<ServerRequest> requests = Channel.CreateUnbounded<ServerRequest>();
        private int requestCount;

        public int RequestCount => Volatile.Read(ref requestCount);

        public Task<GridData<GridRow>> LoadAsync(GridQuery<GridRow> query, CancellationToken ct)
        {
            var request = new ServerRequest(query, ct);
            Interlocked.Increment(ref requestCount);
            requests.Writer.TryWrite(request);
            return honorCancellation ? request.Completion.Task.WaitAsync(ct) : request.Completion.Task;
        }

        public Task<ServerRequest> NextAsync() => requests.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
    }

    private sealed record ServerRequest(GridQuery<GridRow> Query, CancellationToken Token)
    {
        public GridState<GridRow> State => Query.State;

        public TaskCompletionSource<GridData<GridRow>> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Complete(GridRow[] items, int? totalItems = null) =>
            Completion.SetResult(new GridData<GridRow> { Items = items, TotalItems = totalItems ?? items.Length });

        public void Fail() => Completion.SetException(new InvalidOperationException("Test server failure."));
    }
}
