using Bunit;
using FluentAssertions;
using MudBlazor;
using PRLab.Management.Web.Models.DataGrid;

namespace PRLab.Management.Web.Tests.Components.Common;

public sealed partial class PRLabDataGridTests
{
    [Fact]
    public async Task Selection_WhenServerPageChanges_ShouldOnlySelectLoadedRowsAndPreserveOtherPages()
    {
        var probe = new ServerProbe();
        var changes = new List<IReadOnlyCollection<GridRow>>();
        var firstPage = new[] { new GridRow("First"), new GridRow("Second") };
        var secondPage = new[] { new GridRow("Third"), new GridRow("Fourth") };
        var cut = RenderServerGrid(probe, parameters => parameters
            .Add(component => component.Selectable, true)
            .Add(component => component.OnSelectionChanged, items => changes.Add(items)));
        (await probe.NextAsync()).Complete(firstPage, 25);
        cut.WaitForAssertion(() => RowNamesForSelection(cut).Should().Equal("First", "Second"));

        await ToggleHeaderAsync(cut, true);
        changes.Should().ContainSingle().Which.Should().BeEquivalentTo(firstPage);
        HeaderSelection(cut).Value.Should().BeTrue();

        var paging = cut.Find("button[aria-label='Next page']").ClickAsync();
        (await probe.NextAsync()).Complete(secondPage, 25);
        await paging;
        cut.WaitForAssertion(() => RowNamesForSelection(cut).Should().Equal("Third", "Fourth"));
        HeaderSelection(cut).Value.Should().BeFalse();
        changes.Should().HaveCount(1);

        await ToggleHeaderAsync(cut, true);
        changes[1].Should().BeEquivalentTo(firstPage.Concat(secondPage));
        await ToggleHeaderAsync(cut, false);
        changes[2].Should().BeEquivalentTo(firstPage);

        var previous = cut.Find("button[aria-label='Previous page']").ClickAsync();
        (await probe.NextAsync()).Complete(firstPage, 25);
        await previous;
        cut.WaitForAssertion(() => RowNamesForSelection(cut).Should().Equal("First", "Second"));
        HeaderSelection(cut).Value.Should().BeTrue();
        changes.Should().HaveCount(3);
        probe.RequestCount.Should().Be(3);
    }

    [Fact]
    public async Task Selection_WhenServerReturnsNewInstancesWithMatchingIdentity_ShouldKeepCurrentItemSelected()
    {
        var probe = new ServerProbe();
        var exports = new List<IReadOnlyCollection<GridRow>>();
        var initial = new GridRow("Item", new("Old value"));
        var updated = new GridRow("Item", new("New value"));
        var comparer = EqualityComparer<GridRow>.Create(
            (first, second) => first?.Name == second?.Name,
            item => item.Name.GetHashCode());
        var cut = RenderServerGrid(probe, parameters => parameters
            .Add(component => component.Selectable, true)
            .Add(component => component.SelectionComparer, comparer)
            .Add(component => component.OnExport, items => exports.Add(items)));
        (await probe.NextAsync()).Complete([initial], 25);
        cut.WaitForAssertion(() => RowNamesForSelection(cut).Should().Equal("Item"));
        await ToggleRowAsync(cut, 0, true);

        var paging = cut.Find("button[aria-label='Next page']").ClickAsync();
        (await probe.NextAsync()).Complete([new("Other")], 25);
        await paging;
        var previous = cut.Find("button[aria-label='Previous page']").ClickAsync();
        (await probe.NextAsync()).Complete([updated], 25);
        await previous;

        cut.WaitForAssertion(() =>
        {
            RowNamesForSelection(cut).Should().Equal("Item");
            HeaderSelection(cut).Value.Should().BeTrue();
            cut.Find("tbody input[type='checkbox']").HasAttribute("checked").Should().BeTrue();
        });
        await ExportButton(cut).ClickAsync();
        exports.Should().ContainSingle().Which.Should().ContainSingle().Which.Should().BeSameAs(updated);
        probe.RequestCount.Should().Be(3);
    }

    [Fact]
    public async Task Selection_WhenServerFilterAndRefreshChange_ShouldClearWithoutExtraRequests()
    {
        var probe = new ServerProbe();
        var changes = new List<IReadOnlyCollection<GridRow>>();
        var item = new GridRow("Item");
        var cut = RenderServerGrid(probe, parameters => parameters
            .Add(component => component.Selectable, true)
            .Add(component => component.OnSelectionChanged, items => changes.Add(items))
            .Add(component => component.OnRefresh, () => { }));
        (await probe.NextAsync()).Complete([item]);
        cut.WaitForAssertion(() => RowNamesForSelection(cut).Should().Equal("Item"));
        await ToggleRowAsync(cut, 0, true);

        var grid = cut.FindComponent<MudDataGrid<GridRow>>();
        var filtering = cut.InvokeAsync(() => grid.Instance.AddFilterAsync(CreateFilter(cut, "Item")));
        (await probe.NextAsync()).Complete([item]);
        await filtering;
        changes.Should().HaveCount(2);
        changes[1].Should().BeEmpty();
        await ToggleRowAsync(cut, 0, true);

        var refresh = cut.FindAll("button").Single(button => button.TextContent.Trim() == "Refresh").ClickAsync();
        (await probe.NextAsync()).Complete([item]);
        await refresh;
        changes.Should().HaveCount(4);
        changes[3].Should().BeEmpty();
        probe.RequestCount.Should().Be(3);
    }

    [Fact]
    public async Task Selection_WhenServerSearchChanges_ShouldClearSelectionAndRequestOnce()
    {
        var probe = new ServerProbe();
        var changes = new List<IReadOnlyCollection<GridRow>>();
        var cut = RenderServerSearchGrid(probe, parameters => parameters
            .Add(component => component.Selectable, true)
            .Add(component => component.OnSelectionChanged, items => changes.Add(items)));
        (await probe.NextAsync()).Complete([new("Barbell")]);
        cut.WaitForAssertion(() => RowNamesForSelection(cut).Should().Equal("Barbell"));
        await ToggleHeaderAsync(cut, true);

        var searching = SearchAsync(cut, "Barbell");
        var request = await probe.NextAsync();
        request.Query.SearchText.Should().Be("Barbell");
        request.Complete([new("Barbell")]);
        await searching;

        changes.Should().HaveCount(2);
        changes[1].Should().BeEmpty();
        probe.RequestCount.Should().Be(2);
    }

    [Fact]
    public async Task Export_WhenServerSortIsLoading_ShouldBeDisabledAndPreserveSelectionAfterLoading()
    {
        var probe = new ServerProbe();
        var changes = new List<IReadOnlyCollection<GridRow>>();
        var item = new GridRow("Item");
        var cut = RenderServerGrid(probe, parameters => parameters
            .Add(component => component.Selectable, true)
            .Add(component => component.OnSelectionChanged, items => changes.Add(items))
            .Add(component => component.OnExport, _ => { }));
        (await probe.NextAsync()).Complete([item]);
        cut.WaitForAssertion(() => RowNamesForSelection(cut).Should().Equal("Item"));
        await ToggleRowAsync(cut, 0, true);

        var grid = cut.FindComponent<MudDataGrid<GridRow>>();
        var sorting = cut.InvokeAsync(() => grid.Instance.SetSortAsync(nameof(GridRow.Name), SortDirection.Descending, row => row.Name));
        var request = await probe.NextAsync();
        cut.WaitForAssertion(() => ExportButton(cut).HasAttribute("disabled").Should().BeTrue());
        request.Complete([item]);
        await sorting;

        cut.WaitForAssertion(() => ExportButton(cut).HasAttribute("disabled").Should().BeFalse());
        ExportButton(cut).TextContent.Trim().Should().Be("Export (1)");
        changes.Should().ContainSingle().Which.Should().Equal(item);
        probe.RequestCount.Should().Be(2);
    }

    [Fact]
    public async Task Selection_WhenSwitchingFromServerToClient_ShouldClearSelection()
    {
        var probe = new ServerProbe();
        var changes = new List<IReadOnlyCollection<GridRow>>();
        var cut = RenderServerGrid(probe, parameters => parameters
            .Add(component => component.Selectable, true)
            .Add(component => component.OnSelectionChanged, items => changes.Add(items)));
        (await probe.NextAsync()).Complete([new("Server item")]);
        cut.WaitForAssertion(() => RowNamesForSelection(cut).Should().Equal("Server item"));
        await ToggleRowAsync(cut, 0, true);

        cut.Render(parameters => parameters
            .Add(component => component.LoadData, (Func<GridQuery<GridRow>, CancellationToken, Task<GridData<GridRow>>>?)null)
            .Add(component => component.Items, new[] { new GridRow("Client item") }));

        cut.WaitForAssertion(() => RowNamesForSelection(cut).Should().Equal("Client item"));
        changes.Should().HaveCount(2);
        changes[1].Should().BeEmpty();
        HeaderSelection(cut).Value.Should().BeFalse();
        probe.RequestCount.Should().Be(1);
    }
}
