using System.Threading.Channels;
using Bunit;
using FluentAssertions;
using Fluxor;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using MudBlazor.Services;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Components.Pages.Equipment;
using PRLab.Management.Web.Modularity;
using PRLab.Management.Web.Store.Equipment;

namespace PRLab.Management.Web.Tests.Components.Pages.Equipment;

public sealed class EquipmentPageTests : BunitContext, IAsyncLifetime
{
    private readonly EquipmentClientProbe client = new();
    private readonly VisibilityClientProbe visibilityClient = new();

    public EquipmentPageTests()
    {
        Services.AddMudServices();
        Services.AddManagementStore();
        Services.AddSingleton<IManagementExportsClient>(new ManagementExportsClient(new HttpClient()));
        Services.AddExerciseAndWorkoutTestClients();
        Services.AddSingleton<IManagementMovementsClient>(new ManagementMovementsClient(new HttpClient()));
        Services.AddSingleton<IManagementMusclesClient>(new ManagementMusclesClient(new HttpClient()));
        Services.AddSingleton<IManagementMovementCategoriesClient>(new ManagementMovementCategoriesClient(new HttpClient()));
        Services.AddSingleton<IManagementEquipmentClient>(client);
        Services.AddSingleton<IManagementVisibilityClient>(visibilityClient);
        Services.AddSingleton<IAppLogger>(new PRLabLogger("Equipment page tests"));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    [Fact]
    public async Task Render_WhenEquipmentLoads_ShouldDisplayGeneratedDtoColumnsAndConfiguredActions()
    {
        var head = Render<HeadOutlet>();
        var cut = await RenderPageAsync();
        var request = await client.NextAsync();
        var equipment = CreateEquipment("Barbell");

        cut.Markup.Should().Contain("Loading equipment");
        request.Completion.SetResult([equipment]);

        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Barbell")
            .And.Contain("A description").And.Contain("Alias A, Alias B"));
        cut.FindComponent<PRLabVisibilitySelector>().Instance.Value.Should().Be(VisibilityScope.Public);
        cut.FindComponent<PRLabDataGrid<EquipmentGetDTO>>().Instance.Items.Should().ContainSingle().Which.Should().BeSameAs(equipment);
        head.WaitForAssertion(() => head.Markup.Should().Contain($"<title>{ManagementPages.Equipment.BrowserTitle}</title>"));
        cut.Find("h1").TextContent.Should().Be(ManagementPages.Equipment.CollectionName);
        var grid = cut.FindComponent<PRLabDataGrid<EquipmentGetDTO>>().Instance;
        grid.SearchPlaceholder.Should().Be(ManagementPages.Equipment.SearchPlaceholder);
        grid.LoadingMessage.Should().Be(ManagementPages.Equipment.LoadingMessage);
        grid.EmptyMessage.Should().Be(ManagementPages.Equipment.EmptyMessage);
        grid.NoMatchingResultsMessage.Should().Be(ManagementPages.Equipment.NoMatchingResultsMessage);
        grid.Selectable.Should().BeTrue();
        cut.Find("thead input[type='checkbox']").Should().NotBeNull();
        cut.Find("tbody input[type='checkbox']").Should().NotBeNull();
        cut.FindAll("button").Single(button => button.TextContent.Trim() == ManagementTexts.Actions.Export)
            .HasAttribute("disabled").Should().BeTrue();
        cut.FindAll("th").Select(header => header.TextContent.Trim()).Should().ContainInOrder(
            ManagementTexts.Columns.Name,
            ManagementTexts.Columns.Visibility,
            ManagementTexts.Columns.Description,
            ManagementTexts.Columns.Aliases,
            ManagementTexts.Columns.Actions);
        cut.FindAll("th").Select(header => header.TextContent.Trim()).Should().NotContain(ManagementTexts.Columns.Id);
        cut.FindAll("button").Single(button => button.TextContent.Trim() == ManagementTexts.Actions.Create)
            .HasAttribute("disabled").Should().BeFalse();
        cut.FindAll("button").Single(button => button.TextContent.Trim() == ManagementTexts.Actions.Refresh)
            .HasAttribute("disabled").Should().BeFalse();
        cut.Find("button[aria-label='Edit']").HasAttribute("disabled").Should().BeFalse();
        cut.Find("button[aria-label='Delete']").HasAttribute("disabled").Should().BeFalse();
        cut.Find("button[aria-label='View']").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public async Task ExportSelectionShowsFilenameAndSavesGeneratedContent()
    {
        var dialogs = Render<MudDialogProvider>();
        var cut = await RenderPageAsync();
        var equipment = CreateEquipment("Barbell");
        (await client.NextAsync()).Completion.SetResult([equipment, CreateEquipment("Dumbbell")]);
        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Barbell"));
        await cut.Find("tbody input[type='checkbox']").ChangeAsync(new ChangeEventArgs { Value = true });
        var invoking = cut.FindAll("button").Single(button => button.TextContent.Trim() == "Export (1)").ClickAsync();

        dialogs.WaitForAssertion(() =>
        {
            dialogs.Find(".mud-dialog-title").TextContent.Trim().Should().Be("Export equipment");
            dialogs.Find(".mud-dialog-content").TextContent.Should().Contain("1 selected");
            dialogs.Find(".mud-dialog input").GetAttribute("value").Should().Be("equipment.import.json");
        });

        await dialogs.Find(".mud-dialog input").InputAsync(new ChangeEventArgs { Value = "selected.json" });
        await dialogs.FindAll(".mud-dialog button").Single(button => button.TextContent.Trim() == "Export").ClickAsync();
        var request = await client.Exports.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        request.Ids.Should().Equal(equipment.Id);
        var bytes = System.Text.Encoding.UTF8.GetBytes("[]");
        request.Completion.SetResult(new FileResponse(200, new Dictionary<string, IEnumerable<string>>(), new MemoryStream(bytes), null, null));
        dialogs.WaitForAssertion(() => dialogs.FindAll(".mud-dialog button").Should().Contain(button => button.TextContent.Trim() == "Save"));

        JSInterop.Setup<bool>("prlabExport.save", _ => true).SetResult(true);
        await dialogs.FindAll(".mud-dialog button").Single(button => button.TextContent.Trim() == "Save").ClickAsync();
        await invoking.WaitAsync(TimeSpan.FromSeconds(5));
        dialogs.WaitForAssertion(() => dialogs.FindAll(".mud-dialog").Should().BeEmpty());
        var invocation = JSInterop.VerifyInvoke("prlabExport.save");
        invocation.Arguments[0].Should().Be("selected.json");
        invocation.Arguments[1].Should().BeEquivalentTo(bytes);
    }

    [Fact]
    public async Task ExportCancellationStopsPendingRequest()
    {
        var dialogs = Render<MudDialogProvider>();
        var cut = await RenderPageAsync();
        (await client.NextAsync()).Completion.SetResult([CreateEquipment("Barbell")]);
        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Barbell"));
        await cut.Find("tbody input[type='checkbox']").ChangeAsync(new ChangeEventArgs { Value = true });
        var invoking = cut.FindAll("button").Single(button => button.TextContent.Trim() == "Export (1)").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Find(".mud-dialog-title").TextContent.Should().Contain("Export equipment"));
        await dialogs.FindAll(".mud-dialog button").Single(button => button.TextContent.Trim() == "Export").ClickAsync();
        var request = await client.Exports.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        await dialogs.FindAll(".mud-dialog button").Single(button => button.TextContent.Trim() == "Cancel").ClickAsync();
        await invoking.WaitAsync(TimeSpan.FromSeconds(5));
        request.Token.IsCancellationRequested.Should().BeTrue();
    }

    [Fact]
    public async Task ExportFailureDisplaysSafeErrorAndAllowsRetry()
    {
        var dialogs = Render<MudDialogProvider>();
        var cut = await RenderPageAsync();
        (await client.NextAsync()).Completion.SetResult([CreateEquipment("Barbell")]);
        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Barbell"));
        await cut.Find("tbody input[type='checkbox']").ChangeAsync(new ChangeEventArgs { Value = true });
        var invoking = cut.FindAll("button").Single(button => button.TextContent.Trim() == "Export (1)").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Find(".mud-dialog-title").TextContent.Should().Contain("Export equipment"));
        await dialogs.FindAll(".mud-dialog button").Single(button => button.TextContent.Trim() == "Export").ClickAsync();
        var request = await client.Exports.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        request.Completion.SetException(new ApiException("Internal technical detail", 500, null,
            new Dictionary<string, IEnumerable<string>>(), null));
        dialogs.WaitForAssertion(() =>
        {
            dialogs.Find(".mud-alert").TextContent.Should().Contain(string.Format(ManagementTexts.Export.Failed, "equipment"));
            dialogs.Markup.Should().NotContain("Internal technical detail");
            dialogs.FindAll(".mud-dialog button").Single(button => button.TextContent.Trim() == "Export")
                .HasAttribute("disabled").Should().BeFalse();
        });

        await dialogs.FindAll(".mud-dialog button").Single(button => button.TextContent.Trim() == "Cancel").ClickAsync();
        await invoking.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task CreateViewAndEdit_WhenClicked_ShouldNavigateToRegisteredRoutes()
    {
        var cut = await RenderPageAsync();
        var equipment = CreateEquipment("Barbell");
        (await client.NextAsync()).Completion.SetResult([equipment]);
        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Barbell"));
        var navigation = Services.GetRequiredService<NavigationManager>();

        await cut.InvokeAsync(() => cut.FindAll("button").Single(button => button.TextContent.Trim() == ManagementTexts.Actions.Create).Click());
        new Uri(navigation.Uri).AbsolutePath.Should().Be(ManagementRoutes.Equipment.Create);

        navigation.NavigateTo(ManagementRoutes.Equipment.List);
        await cut.InvokeAsync(() => cut.FindComponent<MudSelect<VisibilityScope?>>().Find(".mud-input-control").MouseDown());
        new Uri(navigation.Uri).AbsolutePath.Should().Be(ManagementRoutes.Equipment.List);

        await cut.InvokeAsync(() => cut.Find("tbody tr").Click());
        new Uri(navigation.Uri).AbsolutePath.Should().Be(ManagementRoutes.Equipment.GetDetails(equipment.Id));
        navigation.NavigateTo(ManagementRoutes.Equipment.List);
        await cut.InvokeAsync(() => cut.Find("button[aria-label='View']").Click());
        new Uri(navigation.Uri).AbsolutePath.Should().Be(ManagementRoutes.Equipment.GetDetails(equipment.Id));

        await cut.InvokeAsync(() => cut.Find("button[aria-label='Edit']").Click());
        new Uri(navigation.Uri).AbsolutePath.Should().Be(ManagementRoutes.Equipment.GetEdit(equipment.Id));
        client.RequestCount.Should().Be(1);
    }

    [Fact]
    public async Task View_WhenDetailsAreLoaded_ShouldDisplayReadOnlyEquipmentAndNavigation()
    {
        await Services.GetRequiredService<IStore>().InitializeAsync();
        var equipment = CreateEquipment("Barbell");
        var cut = Render<EquipmentDetails>(parameters => parameters.Add(page => page.Id, equipment.Id));
        var request = await client.Details.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        request.Id.Should().Be(equipment.Id);
        cut.Markup.Should().Contain(ManagementPages.Equipment.LoadingMessage);
        request.Completion.SetResult(equipment);

        cut.WaitForAssertion(() => cut.Markup.Should().Contain(equipment.Name)
            .And.Contain("A description").And.Contain("Public").And.Contain("Alias A, Alias B")
            .And.Contain(equipment.Id.ToString()));
        cut.FindAll("input, textarea, form").Should().BeEmpty();
        cut.FindAll("a").Select(link => link.GetAttribute("href")).Should().Contain(ManagementRoutes.Equipment.List);
        await cut.FindAll("button").Single(button => button.TextContent.Trim() == ManagementTexts.Actions.Edit).ClickAsync();
        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith(ManagementRoutes.Equipment.GetEdit(equipment.Id));
    }

    [Fact]
    public async Task Details_WhenDeletionCancelledOrFails_ShouldStayUntilSuccessfulDeletion()
    {
        await Services.GetRequiredService<IStore>().InitializeAsync();
        var dialogs = Render<MudDialogProvider>();
        var equipment = CreateEquipment("Barbell");
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo(ManagementRoutes.Equipment.GetDetails(equipment.Id));
        var cut = Render<EquipmentDetails>(parameters => parameters.Add(page => page.Id, equipment.Id));
        (await client.Details.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5))).Completion.SetResult(equipment);
        cut.WaitForAssertion(() => cut.Markup.Should().Contain(equipment.Name));

        var deleting = cut.FindAll("button").Single(button => button.TextContent.Trim() == ManagementTexts.Actions.Delete).ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain(equipment.Name));
        await dialogs.FindAll("button").Single(button => button.TextContent.Trim() == ManagementTexts.Actions.Cancel).ClickAsync();
        await deleting;
        client.Deletions.Reader.TryRead(out _).Should().BeFalse();
        navigation.Uri.Should().EndWith(ManagementRoutes.Equipment.GetDetails(equipment.Id));

        deleting = cut.FindAll("button").Single(button => button.TextContent.Trim() == ManagementTexts.Actions.Delete).ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain(ManagementTexts.Messages.ConfirmDeleteTitle));
        await dialogs.FindAll("button").Single(button => button.TextContent.Trim() == ManagementTexts.Actions.Delete).ClickAsync();
        await deleting;
        var failed = await client.Deletions.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        failed.Id.Should().Be(equipment.Id);
        cut.WaitForAssertion(() => cut.FindAll("button").Single(button => button.TextContent.Trim() == ManagementTexts.Actions.Delete)
            .HasAttribute("disabled").Should().BeTrue());
        failed.Completion.SetException(new InvalidOperationException("Test failure"));
        cut.WaitForAssertion(() => cut.FindAll("button").Single(button => button.TextContent.Trim() == ManagementTexts.Actions.Delete)
            .HasAttribute("disabled").Should().BeFalse());
        navigation.Uri.Should().EndWith(ManagementRoutes.Equipment.GetDetails(equipment.Id));
        cut.Markup.Should().Contain(equipment.Name);

        deleting = cut.FindAll("button").Single(button => button.TextContent.Trim() == ManagementTexts.Actions.Delete).ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain(ManagementTexts.Messages.ConfirmDeleteTitle));
        await dialogs.FindAll("button").Single(button => button.TextContent.Trim() == ManagementTexts.Actions.Delete).ClickAsync();
        await deleting;
        var confirmed = await client.Deletions.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        confirmed.Completion.SetResult();
        cut.WaitForAssertion(() => navigation.Uri.Should().EndWith(ManagementRoutes.Equipment.List));
    }

    [Fact]
    public async Task View_WhenDetailsRequestFails_ShouldAllowRetry()
    {
        await Services.GetRequiredService<IStore>().InitializeAsync();
        var equipment = CreateEquipment("Barbell");
        var cut = Render<EquipmentDetails>(parameters => parameters.Add(page => page.Id, equipment.Id));
        var request = await client.Details.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        request.Completion.SetException(new InvalidOperationException("Database details"));
        cut.WaitForAssertion(() => cut.Find(".mud-alert").TextContent.Should().Contain(ManagementPages.Equipment.LoadingFailedMessage));
        var retry = cut.FindAll("button").Single(button => button.TextContent.Trim() == ManagementTexts.Actions.Refresh).ClickAsync();
        var retried = await client.Details.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        retried.Id.Should().Be(equipment.Id);
        retried.Completion.SetResult(equipment);
        await retry;
        cut.WaitForAssertion(() => cut.Markup.Should().Contain(equipment.Name));
    }

    [Fact]
    public async Task Refresh_WhenRequestSucceeds_ShouldDisplayUpdatedEquipment()
    {
        var cut = await RenderPageAsync();
        (await client.NextAsync()).Completion.SetResult([CreateEquipment("Barbell")]);
        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Barbell"));

        cut.WaitForAssertion(() => cut.FindAll("button").Single(button => button.TextContent.Trim() == ManagementTexts.Actions.Refresh).HasAttribute("disabled").Should().BeFalse());
        var refreshing = cut.FindAll("button").Single(button => button.TextContent.Trim() == ManagementTexts.Actions.Refresh).ClickAsync();
        (await client.NextAsync()).Completion.SetResult([CreateEquipment("Dumbbell")]);
        await refreshing;

        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Dumbbell").And.NotContain("Barbell"));
        client.RequestCount.Should().Be(2);
    }

    [Theory]
    [InlineData("barb")]
    [InlineData("steel bar")]
    [InlineData("oly bar")]
    public async Task Search_WhenMatchingEquipmentField_ShouldDisplayEquipmentWithoutAdditionalApiRequest(string search)
    {
        var cut = await RenderPageAsync();
        var equipment = CreateEquipment("Barbell");
        equipment.Descriptor.Content = "Long steel bar";
        equipment.Aliases = ["Oly bar", "BB"];
        (await client.NextAsync()).Completion.SetResult([equipment, CreateEquipment("Dumbbell")]);
        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Barbell").And.Contain("Dumbbell"));

        var searchInput = cut.FindComponent<PRLabSearchInput>();
        searchInput.Instance.Placeholder.Should().Be("Search equipment...");
        await cut.InvokeAsync(() => searchInput.Instance.ValueChanged.InvokeAsync(search));

        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Barbell").And.NotContain("Dumbbell"));
        client.RequestCount.Should().Be(1);
    }

    [Fact]
    public async Task Search_WhenMatchingOnlyEquipmentId_ShouldNotFindEquipment()
    {
        var cut = await RenderPageAsync();
        var equipment = CreateEquipment("Barbell");
        equipment.Id = Guid.Parse("cad20123-0000-0000-0000-000000000001");
        (await client.NextAsync()).Completion.SetResult([equipment]);
        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Barbell"));
        var grid = cut.FindComponent<PRLabDataGrid<EquipmentGetDTO>>().Instance;
        grid.SearchFields.Select(field => field.Key).Should().Equal("name", "description", "aliases");

        await cut.InvokeAsync(() => cut.FindComponent<PRLabSearchInput>().Instance.ValueChanged.InvokeAsync("cad20123"));

        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain(ManagementPages.Equipment.NoMatchingResultsMessage));
        client.RequestCount.Should().Be(1);
    }

    [Fact]
    public async Task Refresh_WhenRequestFails_ShouldPreserveCollectionAndShowSafeError()
    {
        var cut = await RenderPageAsync();
        (await client.NextAsync()).Completion.SetResult([CreateEquipment("Barbell")]);
        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Barbell"));

        cut.WaitForAssertion(() => cut.FindAll("button").Single(button => button.TextContent.Trim() == ManagementTexts.Actions.Refresh).HasAttribute("disabled").Should().BeFalse());
        var refresh = cut.FindAll("button").Single(button => button.TextContent.Trim() == "Refresh").ClickAsync();
        var request = await client.NextAsync();
        cut.Find("tbody").TextContent.Should().Contain("Barbell");
        request.Completion.SetException(new InvalidOperationException("Internal test exception."));
        await refresh;

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Unable to load equipment from the Management API."));
        cut.Find("tbody").TextContent.Should().Contain("Barbell");
        cut.Markup.Should().NotContain("Internal test exception.");
    }

    [Fact]
    public async Task Render_WhenCollectionIsEmpty_ShouldShowEquipmentEmptyState()
    {
        var cut = await RenderPageAsync();

        (await client.NextAsync()).Completion.SetResult([]);

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("No equipment found."));
        Services.GetRequiredService<IState<EquipmentState>>().Value.ListLoadingState.IsLoaded.Should().BeTrue();
    }

    [Fact]
    public async Task Dispatch_WhenEquipmentIsAlreadyLoading_ShouldIgnoreOverlappingRequests()
    {
        var cut = await RenderPageAsync();
        var request = await client.NextAsync();
        var dispatcher = Services.GetRequiredService<IDispatcher>();

        await cut.InvokeAsync(() => dispatcher.Dispatch(new LoadEquipmentAction()));
        request.Completion.SetResult([CreateEquipment("Barbell")]);

        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Barbell"));
        client.RequestCount.Should().Be(1);
    }

    [Fact]
    public async Task Dispatch_WhenTheSameLoadActionIsReplayed_ShouldExecuteEquipmentEffectOnlyOnce()
    {
        await Services.GetRequiredService<IStore>().InitializeAsync();
        var dispatcher = Services.GetRequiredService<IDispatcher>();
        var action = new LoadEquipmentAction();
        dispatcher.Dispatch(action);
        var request = await client.NextAsync();

        dispatcher.Dispatch(action);
        var cut = await RenderPageAsync();
        request.Completion.SetResult([CreateEquipment("Barbell")]);
        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Barbell"));
        dispatcher.Dispatch(action);

        client.RequestCount.Should().Be(1);
    }

    [Fact]
    public async Task Render_WhenEquipmentIsCached_ShouldReuseStoreOnReturnToPage()
    {
        await Services.GetRequiredService<IStore>().InitializeAsync();
        Render<MudPopoverProvider>();
        var host = Render<DynamicComponent>(parameters => parameters.Add(component => component.Type, typeof(EquipmentPage)));
        var cut = host.FindComponent<EquipmentPage>();
        (await client.NextAsync()).Completion.SetResult([CreateEquipment("Barbell")]);
        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Barbell"));
        host.Render(parameters => parameters.Add(component => component.Type, typeof(MudText)));
        host.Render(parameters => parameters.Add(component => component.Type, typeof(EquipmentPage)));

        var returned = host.FindComponent<EquipmentPage>();

        returned.Find("tbody").TextContent.Should().Contain("Barbell");
        client.RequestCount.Should().Be(1);
    }

    private static EquipmentGetDTO CreateEquipment(string name) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Visibility = VisibilityScope.Public,
        Descriptor = new DescriptionGetDTO { Content = "A description" },
        Aliases = ["Alias A", "Alias B"]
    };

    [Fact]
    public async Task Visibility_WhenChanged_ShouldKeepConfirmedValueUntilSuccessAndPreserveItOnFailure()
    {
        var snackbars = Render<MudSnackbarProvider>();
        var cut = await RenderPageAsync();
        var equipment = CreateEquipment("Barbell");
        (await client.NextAsync()).Completion.SetResult([equipment]);
        cut.WaitForAssertion(() => cut.FindComponent<PRLabVisibilitySelector>().Instance.Value.Should().Be(VisibilityScope.Public));

        await cut.InvokeAsync(() => cut.FindComponent<MudSelect<VisibilityScope?>>().Instance.ValueChanged.InvokeAsync(VisibilityScope.Private));
        var request = await visibilityClient.NextAsync();
        request.EntityType.Should().Be(EntityType.Equipment);
        request.Id.Should().Be(equipment.Id);
        request.Visibility.Should().Be(VisibilityScope.Private);
        cut.WaitForAssertion(() =>
        {
            cut.FindComponent<PRLabVisibilitySelector>().Instance.Value.Should().Be(VisibilityScope.Public);
            cut.FindComponent<MudSelect<VisibilityScope?>>().Instance.Disabled.Should().BeTrue();
        });
        request.Completion.SetResult();
        cut.WaitForAssertion(() => cut.FindComponent<PRLabVisibilitySelector>().Instance.Value.Should().Be(VisibilityScope.Private));
        snackbars.WaitForAssertion(() => snackbars.Markup.Should().Contain(ManagementTexts.Messages.EquipmentVisibilityUpdated));

        await cut.InvokeAsync(() => cut.FindComponent<MudSelect<VisibilityScope?>>().Instance.ValueChanged.InvokeAsync(VisibilityScope.Shared));
        (await visibilityClient.NextAsync()).Completion.SetException(new InvalidOperationException("Unexpected error"));
        cut.WaitForAssertion(() =>
        {
            cut.FindComponent<PRLabVisibilitySelector>().Instance.Value.Should().Be(VisibilityScope.Private);
            cut.FindComponent<MudSelect<VisibilityScope?>>().Instance.Disabled.Should().BeFalse();
        });
        snackbars.WaitForAssertion(() => snackbars.Markup.Should().Contain("Unable to change equipment visibility. Try again."));
    }

    private async Task<IRenderedComponent<EquipmentPage>> RenderPageAsync()
    {
        await Services.GetRequiredService<IStore>().InitializeAsync();
        Render<MudPopoverProvider>();
        return Render<EquipmentPage>();
    }

    [Fact]
    public async Task Delete_WhenConfirmed_ShouldRemoveOnlyAfterSuccessAndAllowRetryAfterFailure()
    {
        var dialogs = Render<MudDialogProvider>();
        var cut = await RenderPageAsync();
        var equipment = CreateEquipment("Barbell");
        (await client.NextAsync()).Completion.SetResult([equipment]);
        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Barbell"));
        var clicking = cut.Find("button[aria-label='Delete']").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Delete equipment"));
        client.Deletions.Reader.TryRead(out _).Should().BeFalse();
        await dialogs.FindAll("button").Single(button => button.TextContent.Trim() == "Cancel").ClickAsync();
        await clicking;
        client.Deletions.Reader.TryRead(out _).Should().BeFalse();

        for (var attempt = 0; attempt < 2; attempt++)
        {
            clicking = cut.Find("button[aria-label='Delete']").ClickAsync();
            dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Barbell"));
            await dialogs.FindAll("button").Single(button => button.TextContent.Trim() == "Delete").ClickAsync();
            await clicking;
            var request = await client.Deletions.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
            request.Id.Should().Be(equipment.Id);
            cut.Find("tbody").TextContent.Should().Contain("Barbell");
            await cut.Find("button[aria-label='Delete']").ClickAsync();
            client.Deletions.Reader.TryRead(out _).Should().BeFalse();
            if (attempt == 0)
            {
                request.Completion.SetException(new InvalidOperationException("Failure"));
                cut.WaitForAssertion(() => Services.GetRequiredService<IState<EquipmentState>>().Value.DeletionOperations[equipment.Id].ErrorMessage.Should().NotBeNull());
            }
            else
            {
                request.Completion.SetResult();
                cut.WaitForAssertion(() => Services.GetRequiredService<IState<EquipmentState>>().Value.Items.Should().BeEmpty());
            }
        }
    }

    private sealed class EquipmentClientProbe : IManagementEquipmentClient
    {
        public Task<EquipmentImportPreviewResultDTO> PreviewEquipmentImportAsync(EquipmentImportPreviewDTO? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<EquipmentImportBatchResultDTO> ExecuteEquipmentImportAsync(EquipmentImportExecuteDTO? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Channel<(IReadOnlyCollection<Guid> Ids, CancellationToken Token, TaskCompletionSource<FileResponse> Completion)> Exports { get; } =
            Channel.CreateUnbounded<(IReadOnlyCollection<Guid>, CancellationToken, TaskCompletionSource<FileResponse>)>();

        public Task<FileResponse> ExportEquipmentAsync(EquipmentExportDTO? body = null, CancellationToken cancellationToken = default)
        {
            var completion = new TaskCompletionSource<FileResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
            Exports.Writer.TryWrite((body!.EquipmentIds.ToArray(), cancellationToken, completion));
            return completion.Task.WaitAsync(cancellationToken);
        }

        private readonly Channel<EquipmentRequest> requests = Channel.CreateUnbounded<EquipmentRequest>();
        private int requestCount;
        public Channel<(Guid Id, TaskCompletionSource Completion)> Deletions { get; } = Channel.CreateUnbounded<(Guid, TaskCompletionSource)>();
        public Channel<(Guid Id, TaskCompletionSource<EquipmentGetDTO> Completion)> Details { get; } =
            Channel.CreateUnbounded<(Guid, TaskCompletionSource<EquipmentGetDTO>)>();
        public Task DeleteEquipmentAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Deletions.Writer.TryWrite((id, completion));
            return completion.Task.WaitAsync(cancellationToken);
        }

        public int RequestCount => Volatile.Read(ref requestCount);

        public Task<ICollection<EquipmentGetDTO>> GetAllEquipmentsAsync(CancellationToken cancellationToken = default)
        {
            var request = new EquipmentRequest();
            Interlocked.Increment(ref requestCount);
            requests.Writer.TryWrite(request);
            return request.Completion.Task.WaitAsync(cancellationToken);
        }

        public Task<EquipmentGetDTO> GetEquipmentAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var completion = new TaskCompletionSource<EquipmentGetDTO>(TaskCreationOptions.RunContinuationsAsynchronously);
            Details.Writer.TryWrite((id, completion));
            return completion.Task.WaitAsync(cancellationToken);
        }

        public Task<EquipmentGetDTO> PutEquipmentAsync(Guid id, EquipmentPutDTO? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<EquipmentGetDTO> PostEquipmentAsync(EquipmentPostDTO? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<EquipmentRequest> NextAsync() => requests.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
    }

    private sealed class EquipmentRequest
    {
        public TaskCompletionSource<ICollection<EquipmentGetDTO>> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
