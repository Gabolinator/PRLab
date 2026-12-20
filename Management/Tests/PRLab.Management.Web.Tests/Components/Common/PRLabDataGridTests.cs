using System.Linq.Expressions;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Services;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Tests.Components.Common;

public sealed partial class PRLabDataGridTests : BunitContext, IAsyncLifetime
{
    private readonly IRenderedComponent<MudPopoverProvider> popovers;

    public PRLabDataGridTests()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        popovers = Render<MudPopoverProvider>();
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    [Fact]
    public void Render_WhenItemsAreProvidedWithoutLoadingState_ShouldDisplayCustomColumns()
    {
        var items = new[] { new GridRow("Barbell"), new GridRow("Dumbbell") };

        var cut = RenderGrid(items);

        RowNames(cut).Should().Equal("Barbell", "Dumbbell");
        cut.FindAll("th").Select(header => header.TextContent.Trim()).Should().Contain(["Name", "Custom"]);
        cut.Find("tbody").TextContent.Should().Contain("Item: Barbell").And.Contain("Item: Dumbbell");
    }

    [Fact]
    public async Task Render_WhenSorted_ShouldDisplayItemsInNativeSortOrder()
    {
        var cut = RenderGrid([new("Charlie"), new("Alpha"), new("Bravo")]);
        var grid = cut.FindComponent<MudDataGrid<GridRow>>();

        await cut.InvokeAsync(() => grid.Instance.SetSortAsync(nameof(GridRow.Name), SortDirection.Ascending, item => item.Name));

        RowNames(cut).Should().Equal("Alpha", "Bravo", "Charlie");
        grid.Instance.SortMode.Should().Be(SortMode.Single);
    }

    [Theory]
    [InlineData("Alpha", true)]
    [InlineData("Missing", false)]
    public async Task Render_WhenFiltered_ShouldDisplayMatchesOrNoMatchingResultsMessage(string filter, bool hasMatch)
    {
        var cut = RenderGrid([new("Alpha"), new("Bravo")]);
        var grid = cut.FindComponent<MudDataGrid<GridRow>>();

        await cut.InvokeAsync(() => grid.Instance.AddFilterAsync(CreateFilter(cut, filter)));

        if (hasMatch)
        {
            RowNames(cut).Should().Equal("Alpha");
        }
        else
        {
            cut.Find("tbody").TextContent.Should().Contain("No items match the filters.");
            cut.Markup.Should().NotContain("No items found.");
        }
    }

    [Fact]
    public void Render_WhenPaginationIsEnabled_ShouldDisplayFollowingPage()
    {
        var items = Enumerable.Range(1, 12).Select(number => new GridRow($"Item {number}")).ToArray();
        var cut = RenderGrid(items);

        RowNames(cut).Should().HaveCount(10);
        cut.Find("button[aria-label='Next page']").Click();

        cut.WaitForAssertion(() => RowNames(cut).Should().Equal("Item 11", "Item 12"));
    }

    [Fact]
    public void Render_WhenPaginationIsDisabled_ShouldShowAllClientItems()
    {
        var items = Enumerable.Range(1, 12).Select(number => new GridRow($"Item {number}")).ToArray();

        var cut = RenderGrid(items, parameters => parameters.Add(component => component.ShowPager, false));

        RowNames(cut).Should().HaveCount(12);
        cut.FindComponents<MudDataGridPager<GridRow>>().Should().BeEmpty();
    }

    [Fact]
    public void Render_WhenCollectionIsEmpty_ShouldDisplayConfiguredEmptyMessage()
    {
        var cut = RenderGrid([], parameters => parameters.Add(component => component.EmptyMessage, "No equipment found."));

        cut.Find("tbody").TextContent.Should().Contain("No equipment found.");
        cut.Markup.Should().NotContain("No items match the filters.");
    }

    [Fact]
    public void Render_WhenInitiallyLoading_ShouldShowLoadingWithoutEmptyMessage()
    {
        var cut = RenderGrid([], parameters => parameters
            .Add(component => component.LoadingState, LoadingState.Loading(Guid.NewGuid()))
            .Add(component => component.OnRefresh, () => { }));

        cut.Markup.Should().Contain("Loading data");
        cut.Markup.Should().NotContain("No items found.");
        cut.FindComponents<MudDataGrid<GridRow>>().Should().BeEmpty();
        cut.Find("button[disabled]").TextContent.Should().Contain("Refresh");
    }

    [Fact]
    public void Render_WhenInitialLoadSucceeds_ShouldDisplayData()
    {
        var requestId = Guid.NewGuid();
        var cut = RenderGrid([], parameters => parameters.Add(component => component.LoadingState, LoadingState.Loading(requestId)));

        cut.Render(parameters => parameters
            .Add(component => component.Items, new[] { new GridRow("Barbell") })
            .Add(component => component.LoadingState, LoadingState.Success(requestId)));

        RowNames(cut).Should().Equal("Barbell");
        cut.Markup.Should().NotContain("Loading data");
    }

    [Fact]
    public void Render_WhenInitiallyFailed_ShouldShowErrorWithoutEmptyMessage()
    {
        var cut = RenderGrid([], parameters => parameters
            .Add(component => component.LoadingState, LoadingState.Failure(Guid.NewGuid(), "Request failed."))
            .Add(component => component.OnRefresh, () => { }));

        cut.Markup.Should().Contain("Request failed.");
        cut.Markup.Should().NotContain("No items found.");
        cut.FindComponents<MudDataGrid<GridRow>>().Should().BeEmpty();
        cut.FindAll("button[disabled]").Should().BeEmpty();
    }

    [Fact]
    public void Render_WhenRefreshingLoadedData_ShouldRetainDataAndDisableActions()
    {
        var cut = RenderGrid([new("Barbell")], parameters => parameters
            .Add(component => component.LoadingState, LoadingState.Success(Guid.NewGuid()))
            .Add(component => component.OnView, _ => { })
            .Add(component => component.OnEdit, _ => { })
            .Add(component => component.OnDelete, _ => { })
            .Add(component => component.OnRefresh, () => { })
            .Add(component => component.OnCreate, () => { }));

        cut.Render(parameters => parameters.Add(component => component.LoadingState, LoadingState.Loading(Guid.NewGuid(), true)));

        RowNames(cut).Should().Equal("Barbell");
        cut.FindAll("button[aria-label='View'], button[aria-label='Edit'], button[aria-label='Delete']")
            .Should().HaveCount(3).And.OnlyContain(button => button.HasAttribute("disabled"));
        cut.FindAll("button").Where(button => button.TextContent.Trim() is "Refresh" or "Create")
            .Should().HaveCount(2).And.OnlyContain(button => button.HasAttribute("disabled"));
    }

    [Fact]
    public void Render_WhenRefreshFails_ShouldKeepDataAndDisplayError()
    {
        var cut = RenderGrid([new("Barbell")], parameters => parameters
            .Add(component => component.LoadingState, LoadingState.Success(Guid.NewGuid())));
        var requestId = Guid.NewGuid();
        cut.Render(parameters => parameters.Add(component => component.LoadingState, LoadingState.Loading(requestId, true)));

        cut.Render(parameters => parameters.Add(component => component.LoadingState, LoadingState.Failure(requestId, "Refresh failed.", true)));

        RowNames(cut).Should().Equal("Barbell");
        cut.Markup.Should().Contain("Refresh failed.");
    }

    [Theory]
    [InlineData("View")]
    [InlineData("Edit")]
    [InlineData("Delete")]
    public void RowAction_WhenClicked_ShouldInvokeAssignedCallbackWithSelectedItem(string action)
    {
        var first = new GridRow("Barbell");
        var second = new GridRow("Dumbbell");
        var calls = new List<(string Action, GridRow Item)>();
        var cut = RenderGrid([first, second], parameters => parameters
            .Add(component => component.OnView, item => calls.Add(("View", item)))
            .Add(component => component.OnEdit, item => calls.Add(("Edit", item)))
            .Add(component => component.OnDelete, item => calls.Add(("Delete", item))));

        cut.FindAll("tbody tr")[1].QuerySelector($"button[aria-label='{action}']")!.Click();

        calls.Should().ContainSingle().Which.Should().Be((action, second));
    }

    [Theory]
    [InlineData("Refresh")]
    [InlineData("Create")]
    public void ToolbarAction_WhenClicked_ShouldInvokeAssignedCallback(string action)
    {
        var calls = new List<string>();
        var cut = RenderGrid([new("Barbell")], parameters => parameters
            .Add(component => component.OnRefresh, () => calls.Add("Refresh"))
            .Add(component => component.OnCreate, () => calls.Add("Create")));

        cut.FindAll("button").Single(button => button.TextContent.Trim() == action).Click();

        calls.Should().Equal(action);
    }

    [Fact]
    public void Render_WhenNoCallbacksAreAssigned_ShouldHideActionsColumnAndShowOnlyColumnSelector()
    {
        var cut = RenderGrid([new("Barbell")], parameters => parameters.Add(component => component.ShowPager, false));

        cut.FindAll("th").Should().NotContain(header => header.TextContent.Contains("Actions"));
        cut.FindAll("button[aria-label='View'], button[aria-label='Edit'], button[aria-label='Delete']").Should().BeEmpty();
        cut.Find(".mud-toolbar").TextContent.Trim().Should().Be("Columns");
    }

    [Fact]
    public void Render_WhenOnlyViewAndRefreshAreAssigned_ShouldHideOtherActions()
    {
        var cut = RenderGrid([new("Barbell")], parameters => parameters
            .Add(component => component.OnView, _ => { })
            .Add(component => component.OnRefresh, () => { }));

        cut.FindAll("button[aria-label='View']").Should().ContainSingle();
        cut.FindAll("button[aria-label='Edit'], button[aria-label='Delete']").Should().BeEmpty();
        cut.FindAll("button").Should().NotContain(button => button.TextContent.Trim() == "Create");
    }

    private static RenderFragment GridColumns => builder =>
    {
        builder.OpenComponent<PropertyColumn<GridRow, string>>(0);
        builder.AddAttribute(1, "Property", (Expression<Func<GridRow, string>>)(item => item.Name));
        builder.AddAttribute(2, "Title", "Name");
        builder.AddAttribute(3, "Tag", "name");
        builder.AddAttribute(4, "Hideable", false);
        builder.CloseComponent();

        builder.OpenComponent<TemplateColumn<GridRow>>(5);
        builder.AddAttribute(6, "Title", "Custom");
        builder.AddAttribute(7, "Tag", "custom");
        builder.AddAttribute(8, "CellTemplate", (RenderFragment<CellContext<GridRow>>)(cell => content =>
            content.AddContent(0, $"Item: {cell.Item.Name}")));
        builder.CloseComponent();

        builder.OpenComponent<TemplateColumn<GridRow>>(9);
        builder.AddAttribute(10, "Title", "Description");
        builder.AddAttribute(11, "Tag", "description");
        builder.CloseComponent();

        builder.OpenComponent<TemplateColumn<GridRow>>(12);
        builder.AddAttribute(13, "Title", "Aliases");
        builder.AddAttribute(14, "Tag", "aliases");
        builder.CloseComponent();

        builder.OpenComponent<TemplateColumn<GridRow>>(15);
        builder.AddAttribute(16, "Title", "Id");
        builder.AddAttribute(17, "Tag", "id");
        builder.CloseComponent();

        builder.OpenComponent<TemplateColumn<GridRow>>(18);
        builder.AddAttribute(19, "Title", "Optional");
        builder.AddAttribute(20, "Tag", "optional");
        builder.AddAttribute(21, "Hidden", true);
        builder.CloseComponent();
    };

    private static string[] RowNames(IRenderedComponent<PRLabDataGrid<GridRow>> cut) =>
        cut.FindAll("tbody tr td:first-child").Select(cell => cell.TextContent.Trim()).ToArray();

    private static FilterDefinition<GridRow> CreateFilter(IRenderedComponent<PRLabDataGrid<GridRow>> cut, string value) => new()
    {
        Column = cut.FindComponent<PropertyColumn<GridRow, string>>().Instance,
        Operator = FilterOperator.String.Contains,
        Value = value
    };

    private IRenderedComponent<PRLabDataGrid<GridRow>> RenderGrid(
        IEnumerable<GridRow>? items,
        Action<ComponentParameterCollectionBuilder<PRLabDataGrid<GridRow>>>? configure = null) =>
        Render<PRLabDataGrid<GridRow>>(parameters =>
        {
            parameters.Add(component => component.Items, items).Add(component => component.Columns, GridColumns);
            configure?.Invoke(parameters);
        });

    public sealed record GridRow(
        string Name,
        GridRowDetails? Details = null,
        IReadOnlyList<string?>? Aliases = null,
        Guid? Identifier = null);

    public sealed record GridRowDetails(string? Description);
}
