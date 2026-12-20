using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Tests.Components.Common;

public sealed partial class PRLabDataGridTests
{
    [Fact]
    public void Render_WhenSelectionIsDisabled_ShouldHideSelectionAndExport()
    {
        var cut = RenderGrid([new("Barbell")], parameters => parameters
            .Add(component => component.OnExport, _ => { })
            .Add(component => component.ShowPager, false));

        cut.FindComponents<PRLabGridSelectionHeader<GridRow>>().Should().BeEmpty();
        cut.FindAll("input[type='checkbox']").Should().BeEmpty();
        cut.FindAll("button").Should().NotContain(button => button.TextContent.Trim() == ManagementLabels.Actions.Export);
        cut.Find(".mud-toolbar").TextContent.Trim().Should().Be("Columns");
    }

    [Fact]
    public void Render_WhenSelectionIsEnabled_ShouldShowSelectionFirstAndActionsLastWithoutExport()
    {
        var cut = RenderSelectableGrid([new("Barbell")], parameters => parameters
            .Add(component => component.OnEdit, _ => { })
            .Add(component => component.ShowPager, false));

        cut.FindComponents<PRLabGridSelectionHeader<GridRow>>().Should().ContainSingle();
        cut.Find("th").QuerySelector("input[type='checkbox']").Should().NotBeNull();
        cut.FindAll("th").Last().TextContent.Trim().Should().Be(ManagementLabels.Columns.Actions);
        cut.Find("tbody tr td:first-child input[type='checkbox']").Should().NotBeNull();
        cut.FindAll("button").Should().NotContain(button => button.TextContent.Trim() == ManagementLabels.Actions.Export);
        cut.Find(".mud-toolbar").TextContent.Trim().Should().Be("Columns");
    }

    [Fact]
    public async Task Render_WhenAllActionsConfigured_ShouldKeepToolbarOrderAndInvokeRowActions()
    {
        var row = new GridRow("Barbell");
        var edited = new List<GridRow>();
        var deleted = new List<GridRow>();
        var cut = RenderSearchGrid([row], parameters => parameters
            .Add(component => component.Selectable, true)
            .Add(component => component.OnRefresh, () => { })
            .Add(component => component.OnExport, _ => { })
            .Add(component => component.OnCreate, () => { })
            .Add(component => component.OnEdit, item => edited.Add(item))
            .Add(component => component.OnDelete, item => deleted.Add(item)));

        cut.Find(".mud-toolbar").QuerySelectorAll("button")
            .Select(button => button.TextContent.Trim()).Where(label => label.Length > 0)
            .Should().Equal(ManagementLabels.Actions.Columns, ManagementLabels.Actions.Refresh, ManagementLabels.Actions.Export, ManagementLabels.Actions.Create);
        cut.Find(".mud-toolbar input").Should().NotBeNull();
        await cut.Find("button[aria-label='Edit']").ClickAsync();
        await cut.Find("button[aria-label='Delete']").ClickAsync();
        edited.Should().ContainSingle().Which.Should().BeSameAs(row);
        deleted.Should().ContainSingle().Which.Should().BeSameAs(row);
        HeaderSelection(cut).Value.Should().BeFalse();
    }

    [Fact]
    public async Task Selection_WhenRowsAreSelectedAndDeselected_ShouldNotifyWithReadOnlySnapshotsAndIndeterminateHeader()
    {
        var first = new GridRow("Barbell");
        var second = new GridRow("Dumbbell");
        var changes = new List<IReadOnlyCollection<GridRow>>();
        var cut = RenderSelectableGrid([first, second], parameters => parameters.Add(component => component.OnSelectionChanged, items => changes.Add(items)));

        await ToggleRowAsync(cut, 0, true);

        changes.Should().ContainSingle().Which.Should().Equal(first);
        HeaderSelection(cut).Value.Should().BeNull();
        changes[0].Should().BeAssignableTo<IList<GridRow>>().Which.IsReadOnly.Should().BeTrue();

        await ToggleRowAsync(cut, 1, true);
        changes.Should().HaveCount(2);
        changes[1].Should().BeEquivalentTo(new[] { first, second });
        HeaderSelection(cut).Value.Should().BeTrue();
        changes[0].Should().Equal(first);

        await ToggleRowAsync(cut, 0, false);
        changes.Should().HaveCount(3);
        changes[2].Should().Equal(second);
        HeaderSelection(cut).Value.Should().BeNull();

        await ToggleRowAsync(cut, 1, false);
        changes.Should().HaveCount(4);
        changes[3].Should().BeEmpty();
        HeaderSelection(cut).Value.Should().BeFalse();
    }

    [Fact]
    public async Task Selection_WhenHeaderIsChecked_ShouldSelectAllFilteredClientItemsAcrossPages()
    {
        var matching = Enumerable.Range(1, 12).Select(number => new GridRow($"Item {number:00}", new("Target"))).ToArray();
        var items = matching.Concat([new GridRow("Other", new("Target")), new GridRow("Item excluding search")]).ToArray();
        var changes = new List<IReadOnlyCollection<GridRow>>();
        var cut = RenderSearchGrid(items, parameters => parameters
            .Add(component => component.Selectable, true)
            .Add(component => component.OnSelectionChanged, selected => changes.Add(selected)));
        await SearchAsync(cut, "Target");
        var grid = cut.FindComponent<MudDataGrid<GridRow>>();
        await cut.InvokeAsync(() => grid.Instance.AddFilterAsync(CreateFilter(cut, "Item")));

        await ToggleHeaderAsync(cut, true);

        changes.Should().ContainSingle().Which.Should().BeEquivalentTo(matching);
        HeaderSelection(cut).Value.Should().BeTrue();

        await ToggleHeaderAsync(cut, false);

        changes.Should().HaveCount(2);
        changes[1].Should().BeEmpty();
        HeaderSelection(cut).Value.Should().BeFalse();
    }

    [Fact]
    public async Task Selection_WhenRowIsClickedOutsideCheckbox_ShouldNotSelectIt()
    {
        var changes = new List<IReadOnlyCollection<GridRow>>();
        var cut = RenderSelectableGrid([new("Barbell")], parameters => parameters.Add(component => component.OnSelectionChanged, items => changes.Add(items)));

        await cut.Find("tbody tr").ClickAsync();

        changes.Should().BeEmpty();
        HeaderSelection(cut).Value.Should().BeFalse();
    }

    [Fact]
    public async Task Selection_WhenSortingAndChangingClientPage_ShouldPreservePreviousSelection()
    {
        var items = Enumerable.Range(1, 12).Select(number => new GridRow($"Item {number:00}")).ToArray();
        var changes = new List<IReadOnlyCollection<GridRow>>();
        var cut = RenderSelectableGrid(items, parameters => parameters.Add(component => component.OnSelectionChanged, selected => changes.Add(selected)));
        await ToggleRowAsync(cut, 0, true);
        var grid = cut.FindComponent<MudDataGrid<GridRow>>();

        await cut.InvokeAsync(() => grid.Instance.SetSortAsync(nameof(GridRow.Name), SortDirection.Descending, item => item.Name));
        await cut.Find("button[aria-label='Next page']").ClickAsync();

        changes.Should().ContainSingle().Which.Should().Equal(items[0]);
        cut.FindAll("tbody tr").Last().QuerySelector("input[type='checkbox']")!.HasAttribute("checked").Should().BeTrue();
        HeaderSelection(cut).Value.Should().BeNull();
    }

    [Fact]
    public async Task Selection_WhenGlobalSearchChanges_ShouldClearSelectionOnce()
    {
        var changes = new List<IReadOnlyCollection<GridRow>>();
        var cut = RenderSearchGrid([new("Barbell"), new("Dumbbell")], parameters => parameters
            .Add(component => component.Selectable, true)
            .Add(component => component.OnSelectionChanged, items => changes.Add(items)));
        await ToggleRowAsync(cut, 0, true);

        await SearchAsync(cut, "Barbell");

        changes.Should().HaveCount(2);
        changes[1].Should().BeEmpty();
        RowNamesForSelection(cut).Should().Equal("Barbell");
        HeaderSelection(cut).Value.Should().BeFalse();
    }

    [Fact]
    public async Task Selection_WhenColumnFilterChangesWithoutChangingResults_ShouldClearSelection()
    {
        var changes = new List<IReadOnlyCollection<GridRow>>();
        var cut = RenderSelectableGrid([new("Item A"), new("Item B")], parameters => parameters.Add(component => component.OnSelectionChanged, items => changes.Add(items)));
        await ToggleRowAsync(cut, 0, true);
        var grid = cut.FindComponent<MudDataGrid<GridRow>>();

        await cut.InvokeAsync(() => grid.Instance.AddFilterAsync(CreateFilter(cut, "Item")));

        cut.WaitForAssertion(() => changes.Should().HaveCount(2));
        changes[1].Should().BeEmpty();
        HeaderSelection(cut).Value.Should().BeFalse();
    }

    [Fact]
    public async Task Selection_WhenRefreshInvoked_ShouldClearSelectionAndNotifyOnce()
    {
        var refreshCount = 0;
        var changes = new List<IReadOnlyCollection<GridRow>>();
        var cut = RenderSelectableGrid([new("Barbell")], parameters => parameters
            .Add(component => component.OnSelectionChanged, items => changes.Add(items))
            .Add(component => component.OnRefresh, () => refreshCount++));
        await ToggleRowAsync(cut, 0, true);

        await cut.FindAll("button").Single(button => button.TextContent.Trim() == ManagementLabels.Actions.Refresh).ClickAsync();

        refreshCount.Should().Be(1);
        changes.Should().HaveCount(2);
        changes[1].Should().BeEmpty();
    }

    [Fact]
    public async Task Selection_WhenDisabled_ShouldClearSelectionAndHideColumn()
    {
        var changes = new List<IReadOnlyCollection<GridRow>>();
        var cut = RenderSelectableGrid([new("Barbell")], parameters => parameters.Add(component => component.OnSelectionChanged, items => changes.Add(items)));
        await ToggleRowAsync(cut, 0, true);

        cut.Render(parameters => parameters.Add(component => component.Selectable, false));

        changes.Should().HaveCount(2);
        changes[1].Should().BeEmpty();
        cut.FindComponents<PRLabGridSelectionHeader<GridRow>>().Should().BeEmpty();
    }

    [Fact]
    public async Task Selection_WhenItemCollectionReplaced_ShouldClearOldInstancesEvenWhenValuesAreEqual()
    {
        var changes = new List<IReadOnlyCollection<GridRow>>();
        var cut = RenderSelectableGrid([new("Barbell")], parameters => parameters.Add(component => component.OnSelectionChanged, items => changes.Add(items)));
        await ToggleRowAsync(cut, 0, true);

        cut.Render(parameters => parameters.Add(component => component.Items, new[] { new GridRow("Barbell") }));

        changes.Should().HaveCount(2);
        changes[1].Should().BeEmpty();
        cut.Find("tbody input[type='checkbox']").HasAttribute("checked").Should().BeFalse();
    }

    [Fact]
    public async Task Export_WhenSelected_ShouldInvokeWithReadOnlySnapshotAndPreserveSelection()
    {
        var exports = new List<IReadOnlyCollection<GridRow>>();
        var first = new GridRow("Barbell");
        var second = new GridRow("Dumbbell");
        var cut = RenderSelectableGrid([first, second], parameters => parameters
            .Add(component => component.OnExport, items => exports.Add(items))
            .Add(component => component.ShowPager, false));
        ExportButton(cut).HasAttribute("disabled").Should().BeTrue();
        ExportButton(cut).TextContent.Trim().Should().Be("Export");

        await ToggleRowAsync(cut, 0, true);
        ExportButton(cut).HasAttribute("disabled").Should().BeFalse();
        ExportButton(cut).TextContent.Trim().Should().Be("Export (1)");
        await ToggleRowAsync(cut, 1, true);
        ExportButton(cut).TextContent.Trim().Should().Be("Export (2)");
        await ExportButton(cut).ClickAsync();

        exports.Should().ContainSingle().Which.Should().BeEquivalentTo(new[] { first, second });
        var snapshot = exports[0].Should().BeAssignableTo<IList<GridRow>>().Which;
        snapshot.IsReadOnly.Should().BeTrue();
        var change = () => snapshot.Clear();
        change.Should().Throw<NotSupportedException>();
        ExportButton(cut).TextContent.Trim().Should().Be("Export (2)");
        HeaderSelection(cut).Value.Should().BeTrue();

        await ToggleRowAsync(cut, 1, false);
        snapshot.Should().BeEquivalentTo(new[] { first, second });
    }

    [Fact]
    public async Task Export_WhenAlreadyExecuting_ShouldPreventAnotherSubmission()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var callCount = 0;
        var cut = RenderSelectableGrid([new("Barbell")], parameters => parameters
            .Add(component => component.OnExport, async _ =>
            {
                callCount++;
                started.TrySetResult();
                await completion.Task;
            }));
        await ToggleRowAsync(cut, 0, true);

        var exporting = ExportButton(cut).ClickAsync();
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cut.WaitForAssertion(() => ExportButton(cut).HasAttribute("disabled").Should().BeTrue());
        var exportButton = cut.FindComponents<MudButton>().Single(button => button.Find("button").TextContent.Trim().StartsWith("Export"));
        await cut.InvokeAsync(() => exportButton.Instance.OnClick.InvokeAsync(new MouseEventArgs()));
        callCount.Should().Be(1);
        completion.SetResult();
        await exporting;

        cut.WaitForAssertion(() => ExportButton(cut).HasAttribute("disabled").Should().BeFalse());
        ExportButton(cut).TextContent.Trim().Should().Be("Export (1)");
    }

    [Fact]
    public async Task Export_WhenGridIsLoading_ShouldBeDisabled()
    {
        var cut = RenderSelectableGrid([new("Barbell")], parameters => parameters
            .Add(component => component.OnExport, _ => { })
            .Add(component => component.LoadingState, LoadingState.Success(Guid.NewGuid())));
        await ToggleRowAsync(cut, 0, true);

        cut.Render(parameters => parameters.Add(component => component.LoadingState, LoadingState.Loading(Guid.NewGuid(), true)));

        ExportButton(cut).HasAttribute("disabled").Should().BeTrue();
        ExportButton(cut).TextContent.Trim().Should().Be("Export");
    }

    private static MudCheckBox<bool?> HeaderSelection(IRenderedComponent<PRLabDataGrid<GridRow>> cut) =>
        cut.FindComponent<PRLabGridSelectionHeader<GridRow>>().FindComponent<MudCheckBox<bool?>>().Instance;

    private static Task ToggleHeaderAsync(IRenderedComponent<PRLabDataGrid<GridRow>> cut, bool value) =>
        cut.Find("thead input[type='checkbox']").ChangeAsync(new ChangeEventArgs { Value = value });

    private static Task ToggleRowAsync(IRenderedComponent<PRLabDataGrid<GridRow>> cut, int rowIndex, bool value) =>
        cut.FindAll("tbody tr")[rowIndex].QuerySelector("input[type='checkbox']")!.ChangeAsync(new ChangeEventArgs { Value = value });

    private static string[] RowNamesForSelection(IRenderedComponent<PRLabDataGrid<GridRow>> cut) =>
        cut.FindAll("tbody tr td:nth-child(2)").Select(cell => cell.TextContent.Trim()).ToArray();

    private static AngleSharp.Dom.IElement ExportButton(IRenderedComponent<PRLabDataGrid<GridRow>> cut) =>
        cut.FindAll("button").Single(button => button.TextContent.Trim().StartsWith(ManagementLabels.Actions.Export, StringComparison.Ordinal));

    private IRenderedComponent<PRLabDataGrid<GridRow>> RenderSelectableGrid(
        IEnumerable<GridRow> items,
        Action<ComponentParameterCollectionBuilder<PRLabDataGrid<GridRow>>>? configure = null) =>
        RenderGrid(items, parameters =>
        {
            parameters.Add(component => component.Selectable, true);
            configure?.Invoke(parameters);
        });
}
