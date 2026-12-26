using System.Threading.Channels;
using Bunit;
using FluentAssertions;
using Fluxor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Components.Forms.Equipment;
using PRLab.Management.Web.Components.Pages.Equipment;
using PRLab.Management.Web.Modularity;
using PRLab.Management.Web.Models.ErrorHandling;
using PRLab.Management.Web.Store.Equipment;

namespace PRLab.Management.Web.Tests.Components.Pages.Equipment;

public sealed class EquipmentFormPageTests : BunitContext, IAsyncLifetime
{
    private readonly ClientProbe client = new();

    public EquipmentFormPageTests()
    {
        Services.AddMudServices();
        Services.AddManagementStore();
        Services.AddSingleton<IManagementExportsClient>(new ManagementExportsClient(new HttpClient()));
        Services.AddExerciseAndWorkoutTestClients();
        Services.AddSingleton<IManagementMovementsClient>(new ManagementMovementsClient(new HttpClient()));
        Services.AddSingleton<IManagementMusclesClient>(new ManagementMusclesClient(new HttpClient()));
        Services.AddSingleton<IManagementMovementCategoriesClient>(new ManagementMovementCategoriesClient(new HttpClient()));
        Services.AddSingleton<IManagementEquipmentClient>(client);
        Services.AddSingleton<VisibilityClientProbe>();
        Services.AddSingleton<IManagementVisibilityClient>(services => services.GetRequiredService<VisibilityClientProbe>());
        Services.AddSingleton<IAppLogger>(new PRLabLogger("Equipment form tests"));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    async Task IAsyncLifetime.InitializeAsync()
    {
        await Services.GetRequiredService<IStore>().InitializeAsync();
        Render<MudPopoverProvider>();
    }

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    [Fact]
    public async Task Create_WhenValid_ShouldSubmitOnceAndNavigateAfterSuccess()
    {
        var snackbars = Render<MudSnackbarProvider>();
        var cut = Render<EquipmentCreate>();
        var form = cut.FindComponent<EquipmentForm>();
        form.Instance.Model.Name.Should().BeEmpty();
        form.FindComponents<MudSelect<VisibilityScope?>>().Should().ContainSingle();
        form.FindComponent<MudSelect<VisibilityScope?>>().Instance.Disabled.Should().BeFalse();
        form.Markup.Should().NotContain("Description language");
        cut.Find("button[type='submit']").TextContent.Trim().Should().Be("Create");
        await SetNameAsync(form, "Barbell");
        await form.Find("textarea").InputAsync(new ChangeEventArgs { Value = "Steel bar" });
        var visibility = form.FindComponent<MudSelect<VisibilityScope?>>();
        await cut.InvokeAsync(() => visibility.Instance.SelectOption((object)VisibilityScope.Public));
        form.Instance.Model.Visibility.Should().Be(VisibilityScope.Public);
        await AddAliasAsync(form, " BB ");
        await AddAliasAsync(form, "Olympic bar");
        form.Instance.Model.Aliases.Should().Equal("BB", "Olympic bar");
        await cut.Find("form").SubmitAsync();
        var request = await client.NextMutationAsync();
        request.Create!.Name.Should().Be("Barbell");
        request.Create.Descriptor!.Content.Should().Be("Steel bar");
        request.Create.Descriptor.Language.Should().BeNull();
        request.Create.VisibilityScope.Should().Be(VisibilityScope.Public);
        request.Create.Aliases.Should().Equal("BB", "Olympic bar");
        form.WaitForAssertion(() => form.Instance.LoadingState.IsLoading.Should().BeTrue());
        form.Find("input").HasAttribute("disabled").Should().BeTrue();
        form.Find("textarea").HasAttribute("disabled").Should().BeTrue();
        visibility.Instance.Disabled.Should().BeTrue();
        form.FindComponents<MudTextField<string>>().Single(field => field.Instance.Label == "Alias").Instance.Disabled.Should().BeTrue();
        form.FindComponents<MudChip<string>>().Should().OnlyContain(chip => chip.Instance.Disabled);
        await cut.Find("form").SubmitAsync();
        client.MutationCount.Should().Be(1);

        request.Completion.SetResult(Equipment(Guid.NewGuid(), "Barbell", ["BB", "Olympic bar"]));
        cut.WaitForAssertion(() => NavigationPath().Should().Be(ManagementRoutes.Equipment.List));
        snackbars.WaitForAssertion(() => snackbars.Markup.Should().Contain(ManagementPages.Equipment.CreatedMessage));
    }

    [Fact]
    public async Task Create_WhenValidationFails_ShouldPreserveValuesMapErrorsAndReset()
    {
        var cut = Render<EquipmentCreate>();
        var form = cut.FindComponent<EquipmentForm>();
        await cut.Find("form").SubmitAsync();
        client.MutationCount.Should().Be(0);
        await SetNameAsync(form, "Barbell");
        await AddAliasAsync(form, "BB");
        await cut.Find("form").SubmitAsync();
        var request = await client.NextMutationAsync();
        var problem = new ValidationProblemDetails
        {
            Errors = new Dictionary<string, ICollection<string>>
            {
                ["Name"] = new[] { "Name is already used." },
                ["aliases"] = new[] { "Alias rejected." },
                ["Unknown"] = new[] { "General validation error." }
            }
        };
        request.Completion.SetException(new ApiException<ValidationProblemDetails>("Bad request", 400, null,
            new Dictionary<string, IEnumerable<string>>(), problem, null));
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Name is already used.").And.Contain("General validation error."));
        form.Instance.Model.Name.Should().Be("Barbell");
        form.Instance.Model.Aliases.Should().Equal("BB");
        form.Instance.EditContext.GetValidationMessages(new Microsoft.AspNetCore.Components.Forms.FieldIdentifier(form.Instance.Model, "Aliases"))
            .Should().Contain("Alias rejected.");
        form.Instance.LoadingState.IsLoading.Should().BeFalse();
        await SetNameAsync(form, "Dumbbell");
        cut.WaitForAssertion(() => cut.Markup.Should().NotContain("Name is already used.").And.NotContain("General validation error."));
        await Button(cut, "Reset").ClickAsync();
        form.Instance.Model.Name.Should().BeEmpty();
        form.Instance.Model.Aliases.Should().BeEmpty();
        form.Instance.EditContext.IsModified().Should().BeFalse();
        form.Instance.LoadingState.ErrorMessage.Should().BeNull();
        form.Instance.EditContext.GetValidationMessages().Should().BeEmpty();
    }

    [Fact]
    public async Task Edit_WhenIdentifierChanges_ShouldOnlyUseLatestDetailsAndPreserveWorkingCopy()
    {
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        var cut = Render<EquipmentEdit>(parameters => parameters.Add(component => component.Id, firstId));
        var first = await client.NextDetailsAsync();
        cut.Markup.Should().Contain("Loading equipment");
        cut.Render(parameters => parameters.Add(component => component.Id, secondId));
        var second = await client.NextDetailsAsync();
        first.Id.Should().Be(firstId);
        second.Id.Should().Be(secondId);
        var source = Equipment(secondId, "Dumbbell");
        second.Completion.SetResult(source);
        cut.WaitForAssertion(() => cut.FindComponents<EquipmentForm>().Should().ContainSingle());
        var form = cut.FindComponent<EquipmentForm>();
        form.Instance.Model.Name.Should().Be("Dumbbell");
        form.FindComponent<MudSelect<VisibilityScope?>>().Instance.Disabled.Should().BeTrue();
        form.FindComponents<MudTextField<string>>().Single(field => field.Instance.Label == "Alias")
            .Instance.ReadOnly.Should().BeFalse();
        await SetNameAsync(form, "Updated dumbbell");
        first.Completion.SetResult(Equipment(firstId, "Barbell"));
        await cut.InvokeAsync(() => Services.GetRequiredService<IDispatcher>().Dispatch(new LoadEquipmentFailureAction(Guid.NewGuid(), new ApiErrorResult("Unrelated."))));
        form.Instance.Model.Name.Should().Be("Updated dumbbell");
        source.Name.Should().Be("Dumbbell");
        form.Instance.Model.Aliases.Should().Equal("Alias");
        await AddAliasAsync(form, "DB");
        form.Instance.Model.Aliases.Should().Equal("Alias", "DB");
        source.Aliases.Should().Equal("Alias");
        await Button(cut, "Reset").ClickAsync();
        form.Instance.Model.Name.Should().Be("Dumbbell");
        form.Instance.Model.Aliases.Should().Equal("Alias");
        form.Instance.EditContext.IsModified().Should().BeFalse();

        await SetNameAsync(form, "Updated dumbbell");
        await Button(form, "Clear all").ClickAsync();
        await ConfirmUpdateAsync(cut);
        var mutation = await client.NextMutationAsync();
        mutation.Id.Should().Be(secondId);
        mutation.Update!.Name.Should().Be("Updated dumbbell");
        mutation.Update.Description!.Language.Should().BeNull();
        mutation.Update.Aliases.Should().BeEmpty();
        mutation.Completion.SetResult(Equipment(secondId, "Updated dumbbell", []));
        cut.WaitForAssertion(() => NavigationPath().Should().Be(ManagementRoutes.Equipment.List));
    }

    [Fact]
    public async Task Edit_WhenDetailsNotFound_ShouldShowErrorWithoutForm()
    {
        var cut = Render<EquipmentEdit>(parameters => parameters.Add(component => component.Id, Guid.NewGuid()));
        var request = await client.NextDetailsAsync();
        request.Completion.SetException(new ApiException("Not found", 404, null, new Dictionary<string, IEnumerable<string>>(), null));
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Equipment was not found."));
        cut.FindComponents<EquipmentForm>().Should().BeEmpty();
    }

    [Fact]
    public async Task Edit_WhenVisibilityChangesSeparately_ShouldPreserveWorkingValuesAndResetToConfirmedVisibility()
    {
        var id = Guid.NewGuid();
        var cut = Render<EquipmentEdit>(parameters => parameters.Add(component => component.Id, id));
        (await client.NextDetailsAsync()).Completion.SetResult(Equipment(id, "Barbell"));
        cut.WaitForAssertion(() => cut.FindComponents<EquipmentForm>().Should().ContainSingle());
        var form = cut.FindComponent<EquipmentForm>();
        await SetNameAsync(form, "Changed barbell");
        await cut.InvokeAsync(() => Services.GetRequiredService<IDispatcher>()
            .Dispatch(new ChangeEquipmentVisibilityAction(id, VisibilityScope.Shared)));
        var request = await Services.GetRequiredService<VisibilityClientProbe>().NextAsync();
        request.Completion.SetResult();
        cut.WaitForAssertion(() => form.Instance.Model.Visibility.Should().Be(VisibilityScope.Shared));
        form.Instance.Model.Name.Should().Be("Changed barbell");
        form.Instance.EditContext.IsModified().Should().BeTrue();
        await cut.InvokeAsync(() => Button(cut, "Reset").ClickAsync());
        form.Instance.Model.Name.Should().Be("Barbell");
        form.Instance.Model.Visibility.Should().Be(VisibilityScope.Shared);
        form.Instance.EditContext.IsModified().Should().BeFalse();
    }

    [Fact]
    public async Task Edit_WhenSubmissionFails_ShouldKeepValuesAndIgnoreUnrelatedRequestCompletions()
    {
        var id = Guid.NewGuid();
        var cut = Render<EquipmentEdit>(parameters => parameters.Add(component => component.Id, id));
        (await client.NextDetailsAsync()).Completion.SetResult(Equipment(id, "Barbell"));
        cut.WaitForAssertion(() => cut.FindComponents<EquipmentForm>().Should().ContainSingle());
        var form = cut.FindComponent<EquipmentForm>();
        await SetNameAsync(form, "Updated barbell");
        await ConfirmUpdateAsync(cut);
        var request = await client.NextMutationAsync();
        var dispatcher = Services.GetRequiredService<IDispatcher>();
        await cut.InvokeAsync(() => dispatcher.Dispatch(new EquipmentSubmissionSuccessAction(Guid.NewGuid(), Equipment(id, "Outdated"))));
        form.Instance.LoadingState.IsLoading.Should().BeTrue();
        NavigationPath().Should().NotBe(ManagementRoutes.Equipment.List);

        request.Completion.SetException(new InvalidOperationException("Internal database information"));
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Unable to save changes. Try again.").And.NotContain("Internal database information"));
        form.Instance.Model.Name.Should().Be("Updated barbell");
        form.Instance.LoadingState.IsLoading.Should().BeFalse();
        NavigationPath().Should().NotBe(ManagementRoutes.Equipment.List);
        await Button(cut, "Reset").ClickAsync();
        form.Instance.Model.Name.Should().Be("Barbell");
        form.Instance.LoadingState.ErrorMessage.Should().BeNull();
        form.Instance.EditContext.IsModified().Should().BeFalse();

        var freshCreate = Render<EquipmentCreate>();
        freshCreate.FindComponent<EquipmentForm>().Instance.LoadingState.Should().Be(PRLab.Management.Web.Store.Common.LoadingState.Initial());
        freshCreate.Markup.Should().NotContain("Unable to save changes.");
    }

    [Fact]
    public async Task Edit_WhenUnprocessableEntityReturned_ShouldDisplayValidationDetailAndPreserveValuesUntilReset()
    {
        var id = Guid.NewGuid();
        var cut = Render<EquipmentEdit>(parameters => parameters.Add(component => component.Id, id));
        (await client.NextDetailsAsync()).Completion.SetResult(Equipment(id, "Barbell"));
        cut.WaitForAssertion(() => cut.FindComponents<EquipmentForm>().Should().ContainSingle());
        var form = cut.FindComponent<EquipmentForm>();
        await SetNameAsync(form, "Updated barbell");
        await AddAliasAsync(form, "BB");
        await ConfirmUpdateAsync(cut);
        var request = await client.NextMutationAsync();
        request.Completion.SetException(new ApiException<ValidationProblemDetails>("Technical message", 422, "Raw response",
            new Dictionary<string, IEnumerable<string>>(), new ValidationProblemDetails
            {
                Status = 422,
                Detail = "Review the equipment fields.",
                Errors = new Dictionary<string, ICollection<string>>
                {
                    ["Name"] = new[] { "Name rejected." },
                    ["Aliases[0]"] = new[] { "Alias rejected.", "Choose another alias." }
                }
            }, null));

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Review the equipment fields.").And.Contain("Alias rejected."));
        form.Instance.Model.Name.Should().Be("Updated barbell");
        form.Instance.Model.Aliases.Should().Equal("Alias", "BB");
        form.Instance.EditContext.GetValidationMessages(new FieldIdentifier(form.Instance.Model, "Name")).Should().Equal("Name rejected.");
        form.Instance.EditContext.GetValidationMessages(new FieldIdentifier(form.Instance.Model, "Aliases")).Should().Equal("Alias rejected.", "Choose another alias.");
        form.Instance.LoadingState.IsLoading.Should().BeFalse();
        cut.Markup.Should().NotContain("Technical message").And.NotContain("Raw response");

        await Button(cut, "Reset").ClickAsync();
        form.Instance.Model.Name.Should().Be("Barbell");
        form.Instance.Model.Aliases.Should().Equal("Alias");
        form.Instance.LoadingState.ErrorMessage.Should().BeNull();
        form.Instance.EditContext.GetValidationMessages().Should().BeEmpty();
    }

    [Fact]
    public async Task Cancel_WhenModified_ShouldConfirmAndPreserveChangesUntilDiscarded()
    {
        var dialogs = Render<MudDialogProvider>();
        var cut = Render<EquipmentCreate>();
        var form = cut.FindComponent<EquipmentForm>();
        await AddAliasAsync(form, "BB");
        form.Instance.EditContext.IsModified().Should().BeTrue();
        var cancelling = Button(cut, "Cancel").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Unsaved changes"));
        await Button(dialogs, "Cancel").ClickAsync();
        await cancelling;
        form.Instance.Model.Aliases.Should().Equal("BB");
        NavigationPath().Should().NotBe(ManagementRoutes.Equipment.List);

        cancelling = Button(cut, "Cancel").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Unsaved changes"));
        await Button(dialogs, "Discard").ClickAsync();
        await cancelling;
        NavigationPath().Should().Be(ManagementRoutes.Equipment.List);
        client.MutationCount.Should().Be(0);
        form.Instance.Model.Name.Should().BeEmpty();
        form.Instance.Model.Aliases.Should().BeEmpty();
    }

    [Fact]
    public async Task Aliases_WhenAddedRemovedOrDuplicated_ShouldTrackChangesAndResetCollection()
    {
        var cut = Render<EquipmentCreate>();
        var form = cut.FindComponent<EquipmentForm>();
        await AddAliasAsync(form, " KB ");
        await AddAliasAsync(form, "Kettle bell");
        form.Instance.Model.Aliases.Should().Equal("KB", "Kettle bell");
        form.Instance.EditContext.IsModified().Should().BeTrue();
        await AddAliasAsync(form, "k-b");
        form.Markup.Should().Contain("already exists");
        form.Instance.Model.Aliases.Should().HaveCount(2);
        var chip = form.FindComponents<MudChip<string>>().Single(chip => chip.Instance.Text == "KB");
        await chip.Find(".mud-chip-close-button").ClickAsync();
        form.Instance.Model.Aliases.Should().Equal("Kettle bell");
        await Button(form, "Reset").ClickAsync();
        form.Instance.Model.Aliases.Should().BeEmpty();
        form.Instance.EditContext.IsModified().Should().BeFalse();
        form.Markup.Should().NotContain("already exists");
    }

    [Fact]
    public async Task Edit_WhenDescriptionMissing_ShouldAllowAliasOnlyChangesAndSynchronizeCachedList()
    {
        var equipment = Equipment(Guid.NewGuid(), "Kettlebell", ["KB"]);
        equipment.Descriptor.Content = string.Empty;
        client.ListItems = [equipment];
        var list = Render<EquipmentPage>();
        list.WaitForAssertion(() => list.Markup.Should().Contain("Kettlebell"));
        var cut = Render<EquipmentEdit>(parameters => parameters.Add(component => component.Id, equipment.Id));
        (await client.NextDetailsAsync()).Completion.SetResult(equipment);
        cut.WaitForAssertion(() => cut.FindComponents<EquipmentForm>().Should().ContainSingle());
        var form = cut.FindComponent<EquipmentForm>();
        await AddAliasAsync(form, "Cast iron weight");
        await ConfirmUpdateAsync(cut);
        var mutation = await client.NextMutationAsync();
        mutation.Update!.Description.Should().BeNull();
        mutation.Update.Aliases.Should().Equal("KB", "Cast iron weight");
        var updated = Equipment(equipment.Id, "Kettlebell", ["KB", "Cast iron weight"]);
        updated.Descriptor.Content = string.Empty;
        mutation.Completion.SetResult(updated);
        cut.WaitForAssertion(() => NavigationPath().Should().Be(ManagementRoutes.Equipment.List));
        list.WaitForAssertion(() => list.Find("tbody").TextContent.Should().Contain("Cast iron weight"));
        equipment.Aliases.Should().Equal("KB");
        await list.InvokeAsync(() => list.FindComponent<PRLabSearchInput>().Instance.ValueChanged.InvokeAsync("Cast iron weight"));
        list.WaitForAssertion(() => list.Find("tbody").TextContent.Should().Contain("Kettlebell"));
    }

    [Fact]
    public async Task Cancel_WhenUnmodified_ShouldReturnToListWithoutApiMutation()
    {
        var cut = Render<EquipmentCreate>();
        await Button(cut, "Cancel").ClickAsync();
        NavigationPath().Should().Be(ManagementRoutes.Equipment.List);
        client.MutationCount.Should().Be(0);
    }

    private string NavigationPath() => new Uri(Services.GetRequiredService<NavigationManager>().Uri).AbsolutePath;

    private static Task SetNameAsync(IRenderedComponent<EquipmentForm> form, string name) =>
        form.Find("input").InputAsync(new ChangeEventArgs { Value = name });

    private static async Task AddAliasAsync(IRenderedComponent<EquipmentForm> form, string alias)
    {
        var field = form.FindComponents<MudTextField<string>>().Single(field => field.Instance.Label == "Alias");
        await field.Find("input").InputAsync(new ChangeEventArgs { Value = alias });
        await Button(form, "Add").ClickAsync();
    }

    private static AngleSharp.Dom.IElement Button<T>(IRenderedComponent<T> cut, string text) where T : IComponent =>
        cut.FindAll("button").Single(button => button.TextContent.Trim() == text);

    private static EquipmentGetDTO Equipment(Guid id, string name, ICollection<string>? aliases = null) => new()
    {
        Id = id,
        Name = name,
        Descriptor = new DescriptionGetDTO { Content = "Steel equipment" },
        Visibility = VisibilityScope.Public,
        Aliases = aliases ?? ["Alias"]
    };

    [Fact]
    public async Task Edit_WhenConfirmationCancelledOrDismissed_ShouldPreserveValuesWithoutMutation()
    {
        var dialogs = Render<MudDialogProvider>();
        var id = Guid.NewGuid();
        var cut = Render<EquipmentEdit>(parameters => parameters.Add(component => component.Id, id));
        (await client.NextDetailsAsync()).Completion.SetResult(Equipment(id, "Barbell"));
        cut.WaitForAssertion(() => cut.FindComponents<EquipmentForm>().Should().ContainSingle());
        var form = cut.FindComponent<EquipmentForm>();
        await SetNameAsync(form, "Changed barbell");
        var submitting = cut.Find("form").SubmitAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm update"));
        client.MutationCount.Should().Be(0);
        await Button(dialogs, "Cancel").ClickAsync();
        await submitting;
        form.Instance.Model.Name.Should().Be("Changed barbell");
        client.MutationCount.Should().Be(0);
        submitting = cut.Find("form").SubmitAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm update"));
        await dialogs.Find("button.mud-button-close").ClickAsync();
        await submitting;
        form.Instance.Model.Name.Should().Be("Changed barbell");
        client.MutationCount.Should().Be(0);
    }

    private async Task ConfirmUpdateAsync(IRenderedComponent<EquipmentEdit> cut)
    {
        var dialogs = Render<MudDialogProvider>();
        var submitting = cut.Find("form").SubmitAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm update"));
        await Button(dialogs, "Save changes").ClickAsync();
        await submitting;
    }

    private sealed class ClientProbe : IManagementEquipmentClient
    {
        public Task<EquipmentImportPreviewResultDTO> PreviewEquipmentImportAsync(EquipmentImportPreviewDTO? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<EquipmentImportBatchResultDTO> ExecuteEquipmentImportAsync(EquipmentImportExecuteDTO? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<FileResponse> ExportEquipmentAsync(EquipmentExportDTO? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task DeleteEquipmentAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        private readonly Channel<DetailsRequest> details = Channel.CreateUnbounded<DetailsRequest>();
        private readonly Channel<MutationRequest> mutations = Channel.CreateUnbounded<MutationRequest>();
        private int mutationCount;
        public int MutationCount => Volatile.Read(ref mutationCount);
        public ICollection<EquipmentGetDTO> ListItems { get; set; } = [];

        public Task<DetailsRequest> NextDetailsAsync() => details.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        public Task<MutationRequest> NextMutationAsync() => mutations.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));

        public Task<EquipmentGetDTO> GetEquipmentAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var request = new DetailsRequest(id);
            details.Writer.TryWrite(request);
            return request.Completion.Task.WaitAsync(cancellationToken);
        }

        public Task<EquipmentGetDTO> PostEquipmentAsync(EquipmentPostDTO? body = null, CancellationToken cancellationToken = default) =>
            Submit(new(null, body, null), cancellationToken);

        public Task<EquipmentGetDTO> PutEquipmentAsync(Guid id, EquipmentPutDTO? body = null, CancellationToken cancellationToken = default) =>
            Submit(new(id, null, body), cancellationToken);

        public Task<ICollection<EquipmentGetDTO>> GetAllEquipmentsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(ListItems);

        private Task<EquipmentGetDTO> Submit(MutationRequest request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref mutationCount);
            mutations.Writer.TryWrite(request);
            return request.Completion.Task.WaitAsync(cancellationToken);
        }
    }

    private sealed record DetailsRequest(Guid Id)
    {
        public TaskCompletionSource<EquipmentGetDTO> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private sealed record MutationRequest(Guid? Id, EquipmentPostDTO? Create, EquipmentPutDTO? Update)
    {
        public TaskCompletionSource<EquipmentGetDTO> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
