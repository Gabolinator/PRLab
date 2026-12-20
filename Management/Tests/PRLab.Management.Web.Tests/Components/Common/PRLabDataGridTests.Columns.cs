using Bunit;
using FluentAssertions;
using MudBlazor;
using MudBlazor.Extensions;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Models.DataGrid;

namespace PRLab.Management.Web.Tests.Components.Common;

public sealed partial class PRLabDataGridTests
{
    private static Column<GridRow> Column(IRenderedComponent<PRLabDataGrid<GridRow>> cut, string key) =>
        cut.FindComponent<MudDataGrid<GridRow>>().Instance.RenderedColumns.Single(column => Equals(column.Tag, key));

    private static bool IsHidden(Column<GridRow> column) => column.GetState<bool>(nameof(Column<GridRow>.Hidden));

    private static Task ChooseColumnsAsync(IRenderedComponent<PRLabDataGrid<GridRow>> cut, params string[] keys) =>
        cut.InvokeAsync(() => cut.FindComponent<PRLabGridColumnSelector>().Instance.OnSelectionChanged.InvokeAsync(keys));

    [Fact]
    public async Task Columns_WhenChangedAndRestored_ShouldHonorDeclaredVisibilityAndProtectRequiredColumns()
    {
        var cut = RenderGrid([new("Barbell")], parameters => parameters
            .Add(component => component.Selectable, true)
            .Add(component => component.OnView, _ => { }));

        var selector = cut.FindComponent<PRLabGridColumnSelector>();
        selector.Instance.Options.Select(option => option.Key).Should().Equal("custom", "description", "aliases", "id", "optional");
        foreach (var key in new[] { "name", "select-column", "actions-column" })
        {
            Column(cut, key).Hideable.Should().BeFalse();
            IsHidden(Column(cut, key)).Should().BeFalse();
        }

        IsHidden(Column(cut, "optional")).Should().BeTrue();

        await ChooseColumnsAsync(cut, "aliases", "optional");
        IsHidden(Column(cut, "description")).Should().BeTrue();
        IsHidden(Column(cut, "aliases")).Should().BeFalse();
        IsHidden(Column(cut, "name")).Should().BeFalse();
        IsHidden(Column(cut, "select-column")).Should().BeFalse();
        IsHidden(Column(cut, "actions-column")).Should().BeFalse();

        await cut.InvokeAsync(() => selector.Instance.OnRestoreDefaults.InvokeAsync());
        selector.Instance.Options.Where(option => option.Key != "optional").Should().OnlyContain(option => option.IsVisible);
        IsHidden(Column(cut, "optional")).Should().BeTrue();
    }

    [Fact]
    public async Task Columns_WhenNativePanelIsOpened_ShouldDisableProtectedColumns()
    {
        var cut = RenderGrid([new("Barbell")], parameters => parameters
            .Add(component => component.Selectable, true)
            .Add(component => component.OnView, _ => { }));
        var grid = cut.FindComponent<MudDataGrid<GridRow>>();

        await cut.InvokeAsync(() => grid.Instance.ShowColumnsPanel(new()));

        var switches = popovers.FindComponents<MudSwitch<bool>>();
        switches.Should().Contain(item => item.Instance.Label == "Name" && item.Instance.Disabled);
        switches.Should().Contain(item => item.Instance.Label == "Actions" && item.Instance.Disabled);
        switches.Should().Contain(item => item.Instance.Label == "Description" && !item.Instance.Disabled);

        await popovers.FindAll("button").Single(button => button.TextContent.Trim() == "Hide all").ClickAsync();
        IsHidden(Column(cut, "description")).Should().BeTrue();
        IsHidden(Column(cut, "name")).Should().BeFalse();
        IsHidden(Column(cut, "select-column")).Should().BeFalse();
        IsHidden(Column(cut, "actions-column")).Should().BeFalse();
    }

    [Fact]
    public async Task Columns_WhenChipsAreClicked_ShouldToggleAndRestoreNativeColumns()
    {
        var cut = RenderGrid([new("Barbell")]);
        await cut.FindAll("button").Single(button => button.TextContent.Trim() == "Columns").ClickAsync();
        var chips = popovers.FindComponent<MudChipSet<string>>();
        chips.FindComponents<MudChip<string>>().Select(chip => chip.Instance.Value)
            .Should().Equal("custom", "description", "aliases", "id", "optional");

        await chips.FindAll(".mud-chip").Single(chip => chip.TextContent.Trim() == "Optional").ClickAsync();
        IsHidden(Column(cut, "optional")).Should().BeFalse();

        await popovers.FindAll("button").Single(button => button.TextContent.Trim() == "Restore defaults").ClickAsync();
        IsHidden(Column(cut, "optional")).Should().BeTrue();
    }

    [Fact]
    public async Task Search_WhenColumnVisibilityChanges_ShouldImmediatelyUseVisibleFields()
    {
        var cut = RenderSearchGrid([new("Barbell", new("Iron")), new("Dumbbell")]);
        await SearchAsync(cut, "Iron");
        RowNames(cut).Should().Equal("Barbell");

        await ChooseColumnsAsync(cut, "custom", "aliases", "id");
        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("No items match the filters."));
        await cut.InvokeAsync(() => cut.FindComponent<PRLabGridColumnSelector>().Instance.OnRestoreDefaults.InvokeAsync());
        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Barbell"));

        // Native MudBlazor controls also change the active fields.
        await cut.InvokeAsync(() => Column(cut, "description").ToggleAsync());
        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("No items match the filters."));
        cut.FindComponent<PRLabGridColumnSelector>().Instance.Options.Single(option => option.Key == "description")
            .IsVisible.Should().BeFalse();
    }

    [Fact]
    public async Task Search_WhenNoSearchableColumnsAreVisible_ShouldReturnNoMatchesUntilCleared()
    {
        GridSearchField<GridRow>[] fields = [new("description", row => [row.Details?.Description])];
        var cut = RenderGrid([new("Barbell", new("Iron"))], parameters => parameters
            .Add(component => component.SearchFields, fields)
            .Add(component => component.SearchDebounceInterval, 0));
        await ChooseColumnsAsync(cut, "custom", "id", "aliases");
        await SearchAsync(cut, "Iron");
        cut.Find("tbody").TextContent.Should().Contain("No items match the filters.");

        await SearchAsync(cut, "");
        RowNames(cut).Should().Equal("Barbell");
    }

    [Fact]
    public async Task Search_WhenServerColumnIsHidden_ShouldReloadUsingOnlyVisibleFieldKeys()
    {
        var probe = new ServerProbe();
        var cut = RenderServerSearchGrid(probe);
        (await probe.NextAsync()).Complete([new("Barbell")]);
        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Barbell"));

        var searching = SearchAsync(cut, "Iron");
        (await probe.NextAsync()).Complete([new("Barbell")]);
        await searching;

        var hiding = ChooseColumnsAsync(cut, "custom", "description", "id");
        var request = await probe.NextAsync();
        request.Query.SearchText.Should().Be("Iron");
        request.Query.SearchFields.Should().Equal("name");
        request.Complete([]);
        await hiding;
        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("No items match the filters."));
        probe.RequestCount.Should().Be(3);
    }

    [Fact]
    public async Task RowClick_ShouldInvokeOnlyRowCallbackAndKeepInteractiveControlsIndependent()
    {
        var row = new GridRow("Barbell");
        var clicks = new List<GridRow>();
        var views = new List<GridRow>();
        var cut = RenderSelectableGrid([row], parameters => parameters
            .Add(component => component.OnRowClick, item => clicks.Add(item))
            .Add(component => component.OnView, item => views.Add(item)));

        cut.Find("tbody tr").GetAttribute("style").Should().Contain("cursor: pointer");
        await cut.Find("tbody tr").ClickAsync();
        clicks.Should().Equal(row);
        views.Should().BeEmpty();

        await cut.Find("button[aria-label='View']").ClickAsync();
        await ToggleRowAsync(cut, 0, true);
        clicks.Should().Equal(row);
        views.Should().Equal(row);
        HeaderSelection(cut).Value.Should().BeTrue();
    }
}
