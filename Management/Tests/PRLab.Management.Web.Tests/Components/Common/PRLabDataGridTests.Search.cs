using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Models.DataGrid;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Tests.Components.Common;

public sealed partial class PRLabDataGridTests
{
    private static readonly IReadOnlyList<GridSearchField<GridRow>> clientSearchFields =
    [
        new("name", row => [row.Name]),
        new("description", row => [row.Details?.Description]),
        new("aliases", row => row.Aliases ?? []),
        new("id", row => [row.Identifier?.ToString()])
    ];

    [Theory]
    [InlineData("BARB", "Barbell")]
    [InlineData("  handheld  ", "Dumbbell")]
    [InlineData("ALIAS", "Barbell")]
    [InlineData("cafebabe", "Dumbbell")]
    public async Task Search_WhenMatchingConfiguredValues_ShouldDisplayMatchingItem(string text, string expected)
    {
        var items = new GridRow[]
        {
            new("Barbell", null, [null, "Alias A"]),
            new("Dumbbell", new("Handheld weight"), null, Guid.Parse("cafebabe-0000-0000-0000-000000000001")),
            new("Gym mat", new(null), [null])
        };
        var cut = RenderSearchGrid(items);

        await SearchAsync(cut, text);

        RowNames(cut).Should().Equal(expected);
        items.Select(item => item.Name).Should().Equal("Barbell", "Dumbbell", "Gym mat");
        cut.Instance.Items.Should().BeSameAs(items);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Search_WhenClearedOrWhitespaceOnly_ShouldRestoreItems(string emptyText)
    {
        var cut = RenderSearchGrid([new("Barbell"), new("Dumbbell")]);
        await SearchAsync(cut, "barb");
        RowNames(cut).Should().Equal("Barbell");

        await SearchAsync(cut, emptyText);

        RowNames(cut).Should().Equal("Barbell", "Dumbbell");
    }

    [Fact]
    public async Task Search_WhenClearButtonClicked_ShouldRemoveGlobalFilter()
    {
        var cut = RenderSearchGrid([new("Barbell"), new("Dumbbell")]);
        await SearchAsync(cut, "barb");
        RowNames(cut).Should().Equal("Barbell");

        await cut.Find("button[aria-label='Clear']").ClickAsync();

        RowNames(cut).Should().Equal("Barbell", "Dumbbell");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Search_WhenNoResultsMatch_ShouldDisplayNoMatchingResultsMessage(bool emptyCollection)
    {
        var cut = RenderSearchGrid(emptyCollection ? [] : [new("Barbell")]);

        await SearchAsync(cut, "missing");

        cut.Find("tbody").TextContent.Should().Contain("No items match the filters.");
        cut.Markup.Should().NotContain("No items found.");
    }

    [Fact]
    public void Render_WhenSearchConfiguredWithoutToolbarActions_ShouldShowSearchToolbar()
    {
        var cut = RenderSearchGrid([new("Barbell")]);

        cut.FindComponent<PRLabSearchInput>().Instance.Placeholder.Should().Be("Search test items...");
        cut.FindAll(".mud-toolbar input[placeholder='Search test items...']").Should().ContainSingle();
        cut.FindAll("button").Should().NotContain(button => button.TextContent.Trim() == "Refresh" || button.TextContent.Trim() == "Create");
    }

    [Fact]
    public void Render_WhenNoSearchFieldsAreConfigured_ShouldHideSearch()
    {
        var cut = RenderGrid([new("Barbell")], parameters => parameters.Add(component => component.OnRefresh, () => { }));

        cut.FindComponents<PRLabSearchInput>().Should().BeEmpty();
        cut.FindAll("button").Should().Contain(button => button.TextContent.Trim() == "Refresh");
    }

    [Fact]
    public async Task Search_WhenToolbarActionsAreConfigured_ShouldPreserveCallbacks()
    {
        var calls = new List<string>();
        var cut = RenderSearchGrid([new("Barbell"), new("Dumbbell")], parameters => parameters
            .Add(component => component.OnRefresh, () => calls.Add("Refresh"))
            .Add(component => component.OnCreate, () => calls.Add("Create")));
        await SearchAsync(cut, "Barbell");

        cut.FindAll("button").Single(button => button.TextContent.Trim() == "Refresh").Click();
        cut.FindAll("button").Single(button => button.TextContent.Trim() == "Create").Click();

        calls.Should().Equal("Refresh", "Create");
        RowNames(cut).Should().Equal("Barbell");
    }

    [Fact]
    public async Task Search_WhenColumnFilterIsApplied_ShouldCombineBothFiltersAndPreserveSortOrder()
    {
        var items = new GridRow[]
        {
            new("Alpha weight", new("iron")),
            new("Charlie weight", new("iron")),
            new("Bravo weight", new("wood")),
            new("Other", new("iron"))
        };
        var cut = RenderSearchGrid(items);
        var grid = cut.FindComponent<MudDataGrid<GridRow>>();
        await cut.InvokeAsync(() => grid.Instance.SetSortAsync(nameof(GridRow.Name), SortDirection.Descending, item => item.Name));
        await cut.InvokeAsync(() => grid.Instance.AddFilterAsync(CreateFilter(cut, "weight")));

        await SearchAsync(cut, "iron");

        RowNames(cut).Should().Equal("Charlie weight", "Alpha weight");
        await SearchAsync(cut, "");
        RowNames(cut).Should().Equal("Charlie weight", "Bravo weight", "Alpha weight");
    }

    [Fact]
    public async Task Search_WhenEffectiveTextChanges_ShouldResetPaginationToFirstPage()
    {
        var items = Enumerable.Range(1, 15).Select(number => new GridRow($"Item {number:00}")).ToArray();
        var cut = RenderSearchGrid(items);
        cut.Find("button[aria-label='Next page']").Click();
        RowNames(cut).Should().Equal(items.Skip(10).Select(item => item.Name));

        await SearchAsync(cut, "Item");

        RowNames(cut).Should().Equal(items.Take(10).Select(item => item.Name));
        cut.FindComponent<MudDataGrid<GridRow>>().Instance.CurrentPage.Should().Be(0);
    }

    [Fact]
    public async Task Search_WhenInitialDataIsStillLoading_ShouldDeferFilteringUntilDataArrives()
    {
        var requestId = Guid.NewGuid();
        var cut = RenderSearchGrid([], parameters => parameters.Add(component => component.LoadingState, LoadingState.Loading(requestId)));

        await SearchAsync(cut, "Barbell");

        cut.Markup.Should().Contain("Loading data");
        cut.Markup.Should().NotContain("No items found.").And.NotContain("No items match the filters.");
        cut.Render(parameters => parameters
            .Add(component => component.Items, new[] { new GridRow("Barbell"), new GridRow("Dumbbell") })
            .Add(component => component.LoadingState, LoadingState.Success(requestId)));

        RowNames(cut).Should().Equal("Barbell");
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("duplicate")]
    [InlineData("missing selector")]
    public void Render_WhenSearchFieldConfigurationIsInvalid_ShouldRejectIt(string condition)
    {
        GridSearchField<GridRow> name = new("name", row => [row.Name]);
        GridSearchField<GridRow>[] fields = condition switch
        {
            "empty" => [new(" ", row => [row.Name])],
            "duplicate" => [name, new("NAME", row => [row.Name])],
            _ => [new("name")]
        };

        var act = () => RenderGrid([new("Barbell")], parameters => parameters.Add(component => component.SearchFields, fields));

        act.Should().Throw<InvalidOperationException>();
    }

    private static Task SearchAsync(IRenderedComponent<PRLabDataGrid<GridRow>> cut, string value) =>
        cut.FindComponent<PRLabSearchInput>().Find("input").InputAsync(new ChangeEventArgs { Value = value });

    private IRenderedComponent<PRLabDataGrid<GridRow>> RenderSearchGrid(
        IEnumerable<GridRow> items,
        Action<ComponentParameterCollectionBuilder<PRLabDataGrid<GridRow>>>? configure = null) =>
        RenderGrid(items, parameters =>
        {
            parameters.Add(component => component.SearchFields, clientSearchFields)
                .Add(component => component.SearchPlaceholder, "Search test items...")
                .Add(component => component.SearchDebounceInterval, 0);
            configure?.Invoke(parameters);
        });
}
