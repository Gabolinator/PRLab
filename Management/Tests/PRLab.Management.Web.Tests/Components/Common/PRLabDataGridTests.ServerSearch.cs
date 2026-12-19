using Bunit;
using FluentAssertions;
using MudBlazor;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Models.DataGrid;

namespace PRLab.Management.Web.Tests.Components.Common;

public sealed partial class PRLabDataGridTests
{
    private static readonly IReadOnlyList<GridSearchField<GridRow>> serverSearchFields = [new("name"), new("aliases")];

    [Fact]
    public async Task Search_WhenServerGridIsOnLaterPage_ShouldMakeSingleNormalizedRequestForFirstPage()
    {
        var probe = new ServerProbe();
        var cut = RenderServerSearchGrid(probe);
        var initial = await probe.NextAsync();
        initial.Query.SearchText.Should().BeNull();
        initial.Query.SearchFields.Should().Equal("name", "aliases");
        initial.Complete([new("First")], 25);
        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("First"));
        var paging = cut.Find("button[aria-label='Next page']").ClickAsync();
        var laterPage = await probe.NextAsync();
        laterPage.State.Page.Should().Be(1);
        laterPage.Complete([new("Later")], 25);
        await paging;

        var searching = SearchAsync(cut, "  Barbell  ");
        var request = await probe.NextAsync();
        request.State.Page.Should().Be(0);
        request.State.PageSize.Should().Be(10);
        request.Query.SearchText.Should().Be("Barbell");
        request.Query.SearchFields.Should().Equal("name", "aliases");
        request.Complete([new("Barbell")], 1);
        await searching;
        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Barbell"));

        await SearchAsync(cut, "Barbell ");
        probe.RequestCount.Should().Be(3);

        var clearing = cut.Find("button[aria-label='Clear']").ClickAsync();
        var clearedRequest = await probe.NextAsync();
        clearedRequest.Query.SearchText.Should().BeNull();
        clearedRequest.Query.SearchFields.Should().Equal("name", "aliases");
        clearedRequest.State.Page.Should().Be(0);
        clearedRequest.Complete([new("First")], 25);
        await clearing;

        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("First"));
        probe.RequestCount.Should().Be(4);
    }

    [Fact]
    public async Task Search_WhenSortingFilteringPagingAndRefreshing_ShouldPreserveSearchCriteria()
    {
        var probe = new ServerProbe();
        var refreshCount = 0;
        var cut = RenderServerSearchGrid(probe, parameters => parameters.Add(component => component.OnRefresh, () => refreshCount++));
        (await probe.NextAsync()).Complete([new("First")], 25);
        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("First"));
        var grid = cut.FindComponent<MudDataGrid<GridRow>>();

        var searching = SearchAsync(cut, "Barbell");
        (await probe.NextAsync()).Complete([new("Barbell")], 25);
        await searching;

        var sorting = cut.InvokeAsync(() => grid.Instance.SetSortAsync(nameof(GridRow.Name), SortDirection.Descending, item => item.Name));
        var sortRequest = await probe.NextAsync();
        sortRequest.Query.SearchText.Should().Be("Barbell");
        sortRequest.State.SortDefinitions.Should().ContainSingle().Which.Descending.Should().BeTrue();
        sortRequest.Complete([new("Barbell sorted")], 25);
        await sorting;

        var filtering = cut.InvokeAsync(() => grid.Instance.AddFilterAsync(CreateFilter(cut, "Barr")));
        var filterRequest = await probe.NextAsync();
        filterRequest.Query.SearchText.Should().Be("Barbell");
        filterRequest.State.FilterDefinitions.Should().ContainSingle().Which.Value.Should().Be("Barr");
        filterRequest.Complete([new("Barbell filtered")], 25);
        await filtering;

        var paging = cut.Find("button[aria-label='Next page']").ClickAsync();
        var pageRequest = await probe.NextAsync();
        pageRequest.Query.SearchText.Should().Be("Barbell");
        pageRequest.State.Page.Should().Be(1);
        pageRequest.Complete([new("Barbell later")], 25);
        await paging;
        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Barbell later"));

        var refreshing = cut.FindAll("button").Single(button => button.TextContent.Trim() == "Refresh").ClickAsync();
        var refreshRequest = await probe.NextAsync();
        refreshRequest.Query.SearchText.Should().Be("Barbell");
        refreshRequest.Query.SearchFields.Should().Equal("name", "aliases");
        refreshRequest.State.Page.Should().Be(1);
        refreshRequest.State.SortDefinitions.Should().ContainSingle().Which.Descending.Should().BeTrue();
        refreshRequest.State.FilterDefinitions.Should().ContainSingle().Which.Value.Should().Be("Barr");
        refreshRequest.Complete([new("Barbell refreshed")], 25);
        await refreshing;

        refreshCount.Should().Be(1);
        probe.RequestCount.Should().Be(6);
        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Barbell refreshed"));
    }

    [Fact]
    public async Task Search_WhenPreviousServerSearchCompletesLate_ShouldCancelItAndPreserveLatestResults()
    {
        var probe = new ServerProbe(honorCancellation: false);
        var cut = RenderServerSearchGrid(probe);
        (await probe.NextAsync()).Complete([new("Previously loaded")]);
        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Previously loaded"));

        var firstSearch = SearchAsync(cut, "Old search");
        var first = await probe.NextAsync();
        cut.FindComponent<PRLabSearchInput>().Find("input").HasAttribute("disabled").Should().BeFalse();
        RowNames(cut).Should().Equal("Previously loaded");
        var secondSearch = SearchAsync(cut, "New search");
        var second = await probe.NextAsync();
        first.Token.IsCancellationRequested.Should().BeTrue();
        second.Query.SearchText.Should().Be("New search");
        second.Complete([new("New result")]);
        await secondSearch;
        first.Complete([new("Old result")]);
        await firstSearch;

        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("New result"));
        cut.Markup.Should().NotContain("Unable to load data. Try again.");
        probe.RequestCount.Should().Be(3);
    }

    [Fact]
    public async Task Search_WhenInitialServerLoadIsPending_ShouldPermitSearchingAndShowNoMatchesForEmptyResults()
    {
        var probe = new ServerProbe();
        var cut = RenderServerSearchGrid(probe);
        var initial = await probe.NextAsync();

        cut.FindComponent<PRLabSearchInput>().Find("input").HasAttribute("disabled").Should().BeFalse();
        cut.Markup.Should().NotContain("No items found.").And.NotContain("No items match the filters.");
        var searching = SearchAsync(cut, "Missing");
        var searchRequest = await probe.NextAsync();
        initial.Token.IsCancellationRequested.Should().BeTrue();
        searchRequest.Query.SearchText.Should().Be("Missing");
        searchRequest.Complete([]);
        await searching;

        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("No items match the filters."));
        cut.Markup.Should().NotContain("No items found.");
    }

    [Fact]
    public async Task Search_WhenSwitchingFromClientToServerMode_ShouldReuseConfiguredFieldsAndSearchText()
    {
        var cut = RenderSearchGrid([new("Barbell"), new("Dumbbell")]);
        await SearchAsync(cut, "barbell");
        RowNames(cut).Should().Equal("Barbell");
        var probe = new ServerProbe();

        cut.Render(parameters => parameters
            .Add(component => component.Items, (IEnumerable<GridRow>?)null)
            .Add(component => component.LoadData, probe.LoadAsync));

        var request = await probe.NextAsync();
        request.Query.SearchText.Should().Be("barbell");
        request.Query.SearchFields.Should().Equal("name", "description", "aliases", "id");
        request.Complete([new("Server result")]);

        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Server result"));
        probe.RequestCount.Should().Be(1);
    }

    private IRenderedComponent<PRLabDataGrid<GridRow>> RenderServerSearchGrid(
        ServerProbe probe,
        Action<ComponentParameterCollectionBuilder<PRLabDataGrid<GridRow>>>? configure = null) =>
        RenderServerGrid(probe, parameters =>
        {
            parameters.Add(component => component.SearchFields, serverSearchFields)
                .Add(component => component.SearchDebounceInterval, 0);
            configure?.Invoke(parameters);
        });
}
