using Bunit;
using FluentAssertions;
using Fluxor;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Components.Forms.MovementCategory;
using PRLab.Management.Web.Components.Pages.MovementCategory;
using PRLab.Management.Web.Modularity;
using PRLab.Management.Web.Store.MovementCategory;
using PRLab.Management.Web.Tests.Components.Pages.Equipment;

namespace PRLab.Management.Web.Tests.Components.Pages.MovementCategory;

public sealed class MovementCategoryPageTests : BunitContext, IAsyncLifetime
{
    private readonly CategoryClient client = new();
    private readonly VisibilityClientProbe visibilityClient = new();

    public MovementCategoryPageTests()
    {
        Services.AddMudServices();
        Services.AddManagementStore();
        Services.AddSingleton<IManagementExportsClient>(new ManagementExportsClient(new HttpClient()));
        Services.AddExerciseAndWorkoutTestClients();
        Services.AddSingleton<IManagementMovementsClient>(new ManagementMovementsClient(new HttpClient()));
        Services.AddSingleton<IManagementMusclesClient>(new ManagementMusclesClient(new HttpClient()));
        Services.AddSingleton<IManagementMovementCategoriesClient>(client);
        Services.AddSingleton<IManagementEquipmentClient>(new ManagementEquipmentClient(new HttpClient()));
        Services.AddSingleton<IManagementVisibilityClient>(visibilityClient);
        Services.AddSingleton<IAppLogger>(new PRLabLogger("Movement category tests"));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    async Task IAsyncLifetime.InitializeAsync()
    {
        await Services.GetRequiredService<IStore>().InitializeAsync();
        Render<MudPopoverProvider>();
    }

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    [Fact]
    public async Task List_WhenRowsAreSelected_ShouldEnableExportAndShowSeedExportDialog()
    {
        client.ExtraCategories.Add(new MovementCategoryGetDTO
        {
            Id = Guid.NewGuid(), Name = "Another category", BaseCategory = BaseMovementCategory.Resistance,
            Visibility = VisibilityScope.Private, Description = new() { Content = "Another description" }
        });
        var dialogs = Render<MudDialogProvider>();
        var cut = Render<MovementCategoryPage>();
        cut.WaitForAssertion(() => cut.FindAll("tbody input[type='checkbox']").Should().HaveCount(2));
        await cut.Find("tbody tr").ClickAsync();
        var navigation = Services.GetRequiredService<NavigationManager>();
        var detailsRoute = navigation.Uri;
        detailsRoute.Should().Contain(ManagementRoutes.MovementCategory.List + "/");
        navigation.NavigateTo(ManagementRoutes.MovementCategory.List);
        await cut.Find("button[aria-label='View']").ClickAsync();
        navigation.Uri.Should().Be(detailsRoute);

        cut.Find(".mud-toolbar").QuerySelectorAll("button")
            .Select(button => button.TextContent.Trim()).Where(label => label.Length > 0)
            .Should().Equal(ManagementTexts.Actions.Columns, ManagementTexts.Actions.Refresh, ManagementTexts.Actions.Export, ManagementTexts.Actions.Import, ManagementTexts.Actions.Create);
        cut.FindAll("button").Single(button => button.TextContent.Trim() == "Export")
            .HasAttribute("disabled").Should().BeTrue();

        await cut.FindAll("tbody input[type='checkbox']")[0].ChangeAsync(new ChangeEventArgs { Value = true });
        cut.FindAll("button").Single(button => button.TextContent.Trim() == "Export (1)")
            .HasAttribute("disabled").Should().BeFalse();

        await cut.Find("thead input[type='checkbox']").ChangeAsync(new ChangeEventArgs { Value = true });
        var exporting = cut.FindAll("button").Single(button => button.TextContent.Trim() == "Export (2)").ClickAsync();
        dialogs.WaitForAssertion(() =>
        {
            dialogs.Find(".mud-dialog-title").TextContent.Trim().Should().Be("Export movement category");
            dialogs.Find(".mud-dialog-content").TextContent.Should().Contain("2 selected");
            dialogs.Find(".mud-dialog input").GetAttribute("value").Should().Be("movement-categories.import.json");
        });
        await Button(dialogs, ManagementTexts.Actions.Cancel).ClickAsync();
        await exporting.WaitAsync(TimeSpan.FromSeconds(5));

        cut.FindAll("button").Single(button => button.TextContent.Trim() == "Export (2)")
            .HasAttribute("disabled").Should().BeFalse();
        await cut.Find("thead input[type='checkbox']").ChangeAsync(new ChangeEventArgs { Value = false });
        cut.FindAll("button").Single(button => button.TextContent.Trim() == "Export")
            .HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public async Task Create_WhenValid_ShouldSubmitCategoryAndReturnToList()
    {
        var cut = Render<MovementCategoryCreate>();
        var form = cut.FindComponent<MovementCategoryForm>();
        await cut.Find("form").SubmitAsync();
        client.Created.Should().BeNull();
        await form.FindComponent<MudTextField<string>>().Find("input").InputAsync(new ChangeEventArgs { Value = "Strength" });
        await cut.InvokeAsync(() => form.FindComponent<MudSelect<BaseMovementCategory?>>().Instance.SelectOption((object)BaseMovementCategory.Resistance));
        await form.Find("textarea").InputAsync(new ChangeEventArgs { Value = "Strength description" });
        await cut.Find("form").SubmitAsync();
        cut.WaitForAssertion(() => client.Created.Should().NotBeNull());
        client.Created!.Name.Should().Be("Strength");
        client.Created.BaseCategory.Should().Be(BaseMovementCategory.Resistance);
        client.Created.Visibility.Should().Be(VisibilityScope.Private);
        cut.WaitForAssertion(() => Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith(ManagementRoutes.MovementCategory.List));
    }

    [Fact]
    public async Task Edit_WhenCancelled_ShouldPreserveValuesAndOnlySubmitAfterConfirmation()
    {
        var dialogs = Render<MudDialogProvider>();
        var list = Render<MovementCategoryPage>();
        list.WaitForAssertion(() => list.Markup.Should().Contain(client.Category.Name));
        var cut = Render<MovementCategoryEdit>(parameters => parameters.Add(page => page.Id, client.Category.Id));
        cut.WaitForAssertion(() => cut.FindComponents<MovementCategoryForm>().Should().ContainSingle());
        var form = cut.FindComponent<MovementCategoryForm>();
        await form.FindComponents<MudTextField<string>>().Single(field => field.Instance.Label == "Name")
            .Find("input").InputAsync(new ChangeEventArgs { Value = "Updated strength" });
        var submitting = cut.Find("form").SubmitAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm update"));
        client.Updated.Should().BeNull();
        await Button(dialogs, "Cancel").ClickAsync();
        await submitting;
        form.Instance.Model.Name.Should().Be("Updated strength");
        client.Updated.Should().BeNull();

        submitting = cut.Find("form").SubmitAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm update"));
        await Button(dialogs, "Save changes").ClickAsync();
        await submitting;
        cut.WaitForAssertion(() => client.Updated.Should().NotBeNull());
        client.Updated!.Name.Should().Be("Updated strength");
        client.Updated.BaseMovementCategory.Should().Be(BaseMovementCategory.Resistance);
        list.WaitForAssertion(() => list.Find("tbody").TextContent.Should().Contain("Updated strength"));
    }

    [Fact]
    public async Task ListAndDetails_WhenDeletionFailsOrSucceeds_ShouldSynchronizeConfirmedData()
    {
        var dialogs = Render<MudDialogProvider>();
        var details = Render<MovementCategoryDetails>(parameters => parameters.Add(page => page.Id, client.Category.Id));
        details.WaitForAssertion(() => details.Markup.Should().Contain(client.Category.Name));
        var cut = Render<MovementCategoryPage>();
        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain(client.Category.Name).And.Contain("Resistance"));
        await cut.InvokeAsync(() => cut.FindComponent<MudSelect<VisibilityScope?>>().Instance.ValueChanged.InvokeAsync(VisibilityScope.Public));
        var visibility = await visibilityClient.NextAsync();
        visibility.EntityType.Should().Be(EntityType.MovementCategory);
        visibility.Id.Should().Be(client.Category.Id);
        visibility.Visibility.Should().Be(VisibilityScope.Public);
        visibility.Completion.SetResult();
        var state = Services.GetRequiredService<IState<MovementCategoryState>>();
        cut.WaitForAssertion(() =>
        {
            state.Value.Items.Single().Visibility.Should().Be(VisibilityScope.Public);
            state.Value.Details!.Visibility.Should().Be(VisibilityScope.Public);
        });
        var deleting = cut.Find("button[aria-label='Delete']").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain(client.Category.Name));
        client.DeleteCount.Should().Be(0);
        await Button(dialogs, "Cancel").ClickAsync();
        await deleting;
        client.DeleteCount.Should().Be(0);

        client.FailDelete = true;
        deleting = cut.Find("button[aria-label='Delete']").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm deletion"));
        await Button(dialogs, "Delete").ClickAsync();
        await deleting;
        cut.WaitForAssertion(() => state.Value.DeletionOperations[client.Category.Id].ErrorMessage.Should().NotBeNull());
        state.Value.Items.Should().ContainSingle();

        client.FailDelete = false;
        deleting = cut.Find("button[aria-label='Delete']").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm deletion"));
        await Button(dialogs, "Delete").ClickAsync();
        await deleting;
        cut.WaitForAssertion(() => state.Value.Items.Should().BeEmpty());
        state.Value.Details.Should().BeNull();
        client.DeleteCount.Should().Be(2);
    }

    private static AngleSharp.Dom.IElement Button(IRenderedComponent<MudDialogProvider> component, string text) =>
        component.FindAll("button").Single(button => button.TextContent.Trim() == text);

    [Fact]
    public async Task Details_ShouldNavigateToEditAndOnlyReturnToListAfterConfirmedDeletion()
    {
        var dialogs = Render<MudDialogProvider>();
        var navigation = Services.GetRequiredService<NavigationManager>();
        var detailsRoute = ManagementRoutes.MovementCategory.GetDetails(client.Category.Id);
        navigation.NavigateTo(detailsRoute);
        var details = Render<MovementCategoryDetails>(parameters => parameters.Add(page => page.Id, client.Category.Id));
        details.WaitForAssertion(() => details.Markup.Should().Contain(client.Category.Name));

        await details.FindAll("button").Single(button => button.TextContent.Trim() == "Edit").ClickAsync();
        navigation.Uri.Should().EndWith(ManagementRoutes.MovementCategory.GetEdit(client.Category.Id));
        navigation.NavigateTo(detailsRoute);

        var deleting = details.FindAll("button").Single(button => button.TextContent.Trim() == "Delete").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain(client.Category.Name));
        await Button(dialogs, "Cancel").ClickAsync();
        await deleting;
        client.DeleteCount.Should().Be(0);
        navigation.Uri.Should().EndWith(detailsRoute);

        deleting = details.FindAll("button").Single(button => button.TextContent.Trim() == "Delete").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm deletion"));
        await Button(dialogs, "Delete").ClickAsync();
        await deleting;
        details.WaitForAssertion(() => navigation.Uri.Should().EndWith(ManagementRoutes.MovementCategory.List));
        client.DeleteCount.Should().Be(1);
    }

    [Fact]
    public async Task ImportToolbarNavigatesToCentralImportPageWithMovementCategorySelected()
    {
        var page = Render<MovementCategoryPage>();
        page.WaitForAssertion(() => page.Find("tbody").TextContent.Should().Contain("Resistance category"));
        await page.FindAll("button").Single(button => button.TextContent.Trim() == ManagementTexts.Actions.Import).ClickAsync();
        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith(
            ManagementRoutes.Import.ForEntity(nameof(EntityType.MovementCategory), ManagementRoutes.MovementCategory.List));
    }

    private sealed class CategoryClient : IManagementMovementCategoriesClient
    {
        public Task<MovementCategoryImportPreviewResultDTO> PreviewMovementCategoryImportAsync(MovementCategoryImportPreviewDTO? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<MovementCategoryImportBatchResultDTO> ExecuteMovementCategoryImportAsync(MovementCategoryImportExecuteDTO? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<FileResponse> ExportMovementCategoryAsync(EntityExportDTO? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public MovementCategoryGetDTO Category { get; } = new()
        {
            Id = Guid.NewGuid(), Name = "Resistance category", BaseCategory = BaseMovementCategory.Resistance,
            Visibility = VisibilityScope.Private, Description = new() { Content = "A category description" }
        };
        public MovementCategoryPostDTO? Created { get; private set; }
        public MovementCategoryPutDTO? Updated { get; private set; }
        public bool FailDelete { get; set; }
        public int DeleteCount { get; private set; }
        public List<MovementCategoryGetDTO> ExtraCategories { get; } = [];

        public Task<ICollection<MovementCategoryGetDTO>> GetAllMovementCategoriesAsync(Language? language = null, BaseMovementCategory? baseCategory = null, CancellationToken cancellationToken = default) =>
            Task.FromResult<ICollection<MovementCategoryGetDTO>>([Category, ..ExtraCategories]);

        public Task<MovementCategoryGetDTO> GetMovementCategoryAsync(Guid id, Language? language = null, CancellationToken cancellationToken = default) => Task.FromResult(Category);

        public Task<MovementCategoryGetDTO> GetMovementCategoryByNameAsync(string name, Language? language = null, CancellationToken cancellationToken = default) => Task.FromResult(Category);

        public Task<MovementCategoryGetDTO> CreateMovementCategoryAsync(MovementCategoryPostDTO? body = null, CancellationToken cancellationToken = default)
        {
            Created = body;
            return Task.FromResult(Category);
        }

        public Task<MovementCategoryGetDTO> UpdateMovementCategoryAsync(Guid id, MovementCategoryPutDTO? body = null, CancellationToken cancellationToken = default)
        {
            Updated = body;
            return Task.FromResult(new MovementCategoryGetDTO
            {
                Id = id,
                Name = body!.Name!,
                BaseCategory = body.BaseMovementCategory ?? Category.BaseCategory,
                Description = Category.Description,
                Visibility = Category.Visibility
            });
        }

        public Task DeleteMovementCategoryAsync(Guid id, CancellationToken cancellationToken = default)
        {
            DeleteCount++;
            return FailDelete ? Task.FromException(new InvalidOperationException("Test failure")) : Task.CompletedTask;
        }
    }
}
