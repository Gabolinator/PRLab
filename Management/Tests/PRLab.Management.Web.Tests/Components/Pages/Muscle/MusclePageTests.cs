using Bunit;
using System.Threading.Channels;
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
using PRLab.Management.Web.Components.Forms.Muscle;
using PRLab.Management.Web.Components.Pages.Muscle;
using PRLab.Management.Web.Models.Forms.Muscle;
using PRLab.Management.Web.Modularity;
using PRLab.Management.Web.Store.Muscle;

namespace PRLab.Management.Web.Tests.Components.Pages.Muscle;

public sealed class MusclePageTests : BunitContext, IAsyncLifetime
{
    private readonly MuscleClient client = new();

    public MusclePageTests()
    {
        Services.AddMudServices();
        Services.AddManagementStore();
        Services.AddSingleton<IManagementExportsClient>(new ManagementExportsClient(new HttpClient()));
        Services.AddExerciseAndWorkoutTestClients();
        Services.AddSingleton<IManagementMovementsClient>(new ManagementMovementsClient(new HttpClient()));
        Services.AddSingleton<IManagementMusclesClient>(client);
        Services.AddSingleton<IManagementEquipmentClient>(new ManagementEquipmentClient(new HttpClient()));
        Services.AddSingleton<IManagementMovementCategoriesClient>(new ManagementMovementCategoriesClient(new HttpClient()));
        Services.AddSingleton<IManagementVisibilityClient>(new ManagementVisibilityClient(new HttpClient()));
        Services.AddSingleton<IAppLogger>(new PRLabLogger("Muscle tests"));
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
        client.ExtraMuscles.Add(CreateMuscleOption("Triceps", "Triceps brachii"));
        var dialogs = Render<MudDialogProvider>();
        var cut = Render<MusclePage>();
        cut.WaitForAssertion(() => cut.FindAll("tbody input[type='checkbox']").Should().HaveCount(2));

        cut.Find(".mud-toolbar").QuerySelectorAll("button")
            .Select(button => button.TextContent.Trim()).Where(label => label.Length > 0)
            .Should().Equal(ManagementTexts.Actions.Columns, ManagementTexts.Actions.Refresh, ManagementTexts.Actions.Export, ManagementTexts.Actions.Import, ManagementTexts.Actions.Create);
        Button(cut, ManagementTexts.Actions.Export).HasAttribute("disabled").Should().BeTrue();

        await cut.FindAll("tbody input[type='checkbox']")[0].ChangeAsync(new ChangeEventArgs { Value = true });
        Button(cut, "Export (1)").HasAttribute("disabled").Should().BeFalse();

        await cut.Find("thead input[type='checkbox']").ChangeAsync(new ChangeEventArgs { Value = true });
        var exporting = Button(cut, "Export (2)").ClickAsync();
        dialogs.WaitForAssertion(() =>
        {
            dialogs.Find(".mud-dialog-title").TextContent.Trim().Should().Be("Export muscle");
            dialogs.Find(".mud-dialog-content").TextContent.Should().Contain("2 selected");
            dialogs.Find(".mud-dialog input").GetAttribute("value").Should().Be("muscles.import.json");
        });
        await Button(dialogs, ManagementTexts.Actions.Cancel).ClickAsync();
        await exporting.WaitAsync(TimeSpan.FromSeconds(5));

        Button(cut, "Export (2)").HasAttribute("disabled").Should().BeFalse();
        await cut.Find("thead input[type='checkbox']").ChangeAsync(new ChangeEventArgs { Value = false });
        Button(cut, ManagementTexts.Actions.Export).HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public async Task Create_WhenValid_ShouldSubmitFunctionsAndRolesWithMuscleProperties()
    {
        var cut = Render<MuscleCreate>();
        var form = cut.FindComponent<MuscleForm>();
        await cut.Find("form").SubmitAsync();
        client.Created.Should().BeNull();
        await Field(form, "Name").Find("input").InputAsync(new ChangeEventArgs { Value = "Biceps" });
        await Field(form, "Latin name").Find("input").InputAsync(new ChangeEventArgs { Value = "Biceps brachii" });
        await cut.InvokeAsync(() => form.FindComponent<MudSelect<BodySection?>>().Instance.SelectOption((object)BodySection.UpperBody));
        await cut.InvokeAsync(() => form.FindComponent<MudSelect<MuscleFunction?>>().Instance.SelectOption((object)MuscleFunction.ElbowFlexion));
        await Button(form, "Add").ClickAsync();
        await cut.InvokeAsync(() => form.FindComponent<MudSelect<MuscleFunctionRole>>().Instance.SelectOption((object)MuscleFunctionRole.Secondary));
        await cut.Find("form").SubmitAsync();
        cut.WaitForAssertion(() => client.Created.Should().NotBeNull());
        client.Created!.LatinName.Should().Be("Biceps brachii");
        client.Created.BodySection.Should().Be(BodySection.UpperBody);
        client.Created.Functions.Should().ContainSingle().Which.Role.Should().Be(MuscleFunctionRole.Secondary);
        client.Created.AntagonistIds.Should().BeEmpty();
        cut.WaitForAssertion(() => Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith(ManagementRoutes.Muscle.List));
    }

    [Fact]
    public async Task Create_WhenAntagonistsAreSelected_ShouldSubmitAllSelectedIds()
    {
        var first = CreateMuscleOption("Triceps", "Triceps brachii");
        var second = CreateMuscleOption("Deltoid", "Deltoideus");
        client.ExtraMuscles.AddRange([first, second]);
        var cut = Render<MuscleCreate>();
        var form = cut.FindComponent<MuscleForm>();
        await Field(form, "Name").Find("input").InputAsync(new ChangeEventArgs { Value = "New muscle" });
        await cut.InvokeAsync(() => form.FindComponent<MudSelect<BodySection?>>().Instance.SelectOption((object)BodySection.UpperBody));
        cut.WaitForAssertion(() => form.FindComponent<MudAutocomplete<MuscleAntagonistFormModel>>().Instance.Disabled.Should().BeFalse());

        await SelectAntagonistAsync(form, "Triceps brachii", first.Id);
        await SelectAntagonistAsync(form, "delto", second.Id);
        form.Instance.Model.Antagonists.Select(item => item.Id).Should().Equal(first.Id, second.Id);
        form.FindComponents<MudChip<string>>().Select(chip => chip.Instance.Text).Should().Equal(first.Name, second.Name);
        await cut.Find("form").SubmitAsync();
        cut.WaitForAssertion(() => client.Created.Should().NotBeNull());
        client.Created!.AntagonistIds.Should().Equal(first.Id, second.Id);
    }

    [Fact]
    public async Task Edit_WhenAntagonistsArePreselected_ShouldExcludeSelfAndPersistExplicitClear()
    {
        var first = CreateMuscleOption("Triceps", "Triceps brachii");
        var second = CreateMuscleOption("Deltoid", "Deltoideus");
        var replacement = CreateMuscleOption("Pectoralis", "Pectoralis major");
        client.ExtraMuscles.AddRange([first, second, replacement]);
        client.Muscle.Antagonists =
        [
            new() { Id = first.Id, Name = first.Name },
            new() { Id = second.Id, Name = second.Name }
        ];
        var dialogs = Render<MudDialogProvider>();
        var cut = Render<MuscleEdit>(parameters => parameters.Add(page => page.Id, client.Muscle.Id));
        cut.WaitForAssertion(() => cut.FindComponents<MuscleForm>().Should().ContainSingle());
        var form = cut.FindComponent<MuscleForm>();
        cut.WaitForAssertion(() => form.FindComponent<MudAutocomplete<MuscleAntagonistFormModel>>().Instance.Disabled.Should().BeFalse());
        form.FindComponents<MudChip<string>>().Select(chip => chip.Instance.Text).Should().Equal(first.Name, second.Name);
        form.Instance.Model.Antagonists.Select(item => item.Id).Should().Equal(first.Id, second.Id);

        var picker = form.FindComponent<MudAutocomplete<MuscleAntagonistFormModel>>();
        var choices = await picker.Instance.SearchFunc!("", default)!;
        choices.Select(item => item.Id).Should().Equal(replacement.Id);
        await SelectAntagonistAsync(form, "pectoralis", replacement.Id);
        form.Instance.Model.Antagonists.Should().HaveCount(3);
        var chip = form.FindComponents<MudChip<string>>().Single(item => item.Instance.Text == first.Name);
        await form.InvokeAsync(() => chip.Instance.OnClose.InvokeAsync(chip.Instance));
        form.Instance.Model.Antagonists.Select(item => item.Id).Should().Equal(second.Id, replacement.Id);

        await Button(form, "Reset").ClickAsync();
        form.Instance.Model.Antagonists.Select(item => item.Id).Should().Equal(first.Id, second.Id);
        await Button(form, "Clear all").ClickAsync();
        form.Instance.Model.Antagonists.Should().BeEmpty();
        form.Instance.EditContext.IsModified().Should().BeTrue();

        var submitting = cut.Find("form").SubmitAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm update"));
        client.Updated.Should().BeNull();
        await Button(dialogs, "Cancel").ClickAsync();
        await submitting;
        form.Instance.Model.Antagonists.Should().BeEmpty();
        client.Updated.Should().BeNull();

        submitting = cut.Find("form").SubmitAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm update"));
        await Button(dialogs, "Save changes").ClickAsync();
        await submitting;
        cut.WaitForAssertion(() => client.Updated.Should().NotBeNull());
        client.Updated!.AntagonistIds.Should().NotBeNull().And.BeEmpty();
    }

    private static async Task SelectAntagonistAsync(IRenderedComponent<MuscleForm> form, string term, Guid id)
    {
        var picker = form.FindComponent<MudAutocomplete<MuscleAntagonistFormModel>>();
        picker.Instance.Clearable.Should().BeTrue();
        var options = await picker.Instance.SearchFunc!(term, default)!;
        var option = options.Should().ContainSingle().Which;
        option.Id.Should().Be(id);
        await form.InvokeAsync(() => picker.Instance.SelectOptionAsync(option));
    }

    private static MuscleGetDTO CreateMuscleOption(string name, string latinName) => new()
    {
        Id = Guid.NewGuid(), Name = name, LatinName = latinName, BodySection = BodySection.UpperBody,
        Description = new() { Content = name }, Functions = [], Antagonists = [], Aliases = []
    };

    [Fact]
    public async Task Edit_WhenCancelled_ShouldKeepFunctionChangesUntilConfirmedAndUpdateList()
    {
        var dialogs = Render<MudDialogProvider>();
        var list = Render<MusclePage>();
        list.WaitForAssertion(() => list.Markup.Should().Contain(client.Muscle.Name));
        var cut = Render<MuscleEdit>(parameters => parameters.Add(page => page.Id, client.Muscle.Id));
        cut.WaitForAssertion(() => cut.FindComponents<MuscleForm>().Should().ContainSingle());
        var form = cut.FindComponent<MuscleForm>();
        await Field(form, "Name").Find("input").InputAsync(new ChangeEventArgs { Value = "Updated biceps" });
        await cut.InvokeAsync(() => form.FindComponent<MudSelect<MuscleFunctionRole>>().Instance.SelectOption((object)MuscleFunctionRole.Secondary));
        var submitting = cut.Find("form").SubmitAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm update"));
        client.Updated.Should().BeNull();
        await Button(dialogs, "Cancel").ClickAsync();
        await submitting;
        form.Instance.Model.Name.Should().Be("Updated biceps");
        form.Instance.Model.Functions.Should().ContainSingle().Which.Role.Should().Be(MuscleFunctionRole.Secondary);
        client.Updated.Should().BeNull();

        submitting = cut.Find("form").SubmitAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm update"));
        await Button(dialogs, "Save changes").ClickAsync();
        await submitting;
        cut.WaitForAssertion(() => client.Updated.Should().NotBeNull());
        client.Updated!.Functions.Should().ContainSingle().Which.Role.Should().Be(MuscleFunctionRole.Secondary);
        list.WaitForAssertion(() => list.Find("tbody").TextContent.Should().Contain("Updated biceps").And.Contain("Secondary"));
    }

    [Fact]
    public async Task ViewAndDelete_WhenCancelledOrFailed_ShouldRetainConfirmedMuscle()
    {
        var dialogs = Render<MudDialogProvider>();
        var details = Render<MuscleDetails>(parameters => parameters.Add(page => page.Id, client.Muscle.Id));
        details.WaitForAssertion(() => details.Markup.Should().Contain("Biceps brachii").And.Contain("ElbowFlexion").And.Contain("Primary"));
        var list = Render<MusclePage>();
        list.WaitForAssertion(() => list.Find("tbody").TextContent.Should().Contain(client.Muscle.Name));
        await list.Find("tbody tr").ClickAsync();
        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith(ManagementRoutes.Muscle.GetDetails(client.Muscle.Id));
        Services.GetRequiredService<NavigationManager>().NavigateTo(ManagementRoutes.Muscle.List);
        await list.Find("button[aria-label='View']").ClickAsync();
        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith(ManagementRoutes.Muscle.GetDetails(client.Muscle.Id));
        var deleting = list.Find("button[aria-label='Delete']").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain(client.Muscle.Name));
        client.DeleteCount.Should().Be(0);
        await Button(dialogs, "Cancel").ClickAsync();
        await deleting;
        client.DeleteCount.Should().Be(0);

        var state = Services.GetRequiredService<IState<MuscleState>>();
        client.FailDelete = true;
        deleting = list.Find("button[aria-label='Delete']").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm deletion"));
        await Button(dialogs, "Delete").ClickAsync();
        await deleting;
        list.WaitForAssertion(() => state.Value.DeletionOperations[client.Muscle.Id].ErrorMessage.Should().NotBeNull());
        state.Value.Items.Should().ContainSingle();

        client.FailDelete = false;
        deleting = list.Find("button[aria-label='Delete']").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm deletion"));
        await Button(dialogs, "Delete").ClickAsync();
        await deleting;
        list.WaitForAssertion(() => state.Value.Items.Should().BeEmpty());
        state.Value.Details.Should().BeNull();
        client.DeleteCount.Should().Be(2);
    }

    private static IRenderedComponent<MudTextField<string>> Field(IRenderedComponent<MuscleForm> form, string label) =>
        form.FindComponents<MudTextField<string>>().Single(field => field.Instance.Label == label);

    [Fact]
    public async Task Details_WhenAntagonistLinkIsFollowed_ShouldReloadSameComponentForNewId()
    {
        var antagonist = new MuscleGetDTO
        {
            Id = Guid.NewGuid(), Name = "Triceps", LatinName = "Triceps brachii", BodySection = BodySection.UpperBody,
            Description = new() { Content = "Elbow extensor" },
            Functions = [new() { Function = MuscleFunction.ElbowExtension, Role = MuscleFunctionRole.Primary }],
            Antagonists = [], Aliases = []
        };
        client.Muscle.Antagonists = [new() { Id = antagonist.Id, Name = antagonist.Name }];
        var requests = Channel.CreateUnbounded<(Guid Id, TaskCompletionSource<MuscleGetDTO> Completion)>();
        client.DetailLoader = (id, token) =>
        {
            var completion = new TaskCompletionSource<MuscleGetDTO>(TaskCreationOptions.RunContinuationsAsynchronously);
            requests.Writer.TryWrite((id, completion));
            return completion.Task.WaitAsync(token);
        };

        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo(ManagementRoutes.Muscle.GetDetails(client.Muscle.Id));
        var details = Render<MuscleDetails>(parameters => parameters.Add(page => page.Id, client.Muscle.Id));
        var instance = details.Instance;
        var first = await requests.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        first.Id.Should().Be(client.Muscle.Id);
        first.Completion.SetResult(client.Muscle);
        details.WaitForAssertion(() => details.FindAll("a").Single(link => link.TextContent.Trim() == antagonist.Name)
            .GetAttribute("href").Should().Be(ManagementRoutes.Muscle.GetDetails(antagonist.Id)));

        navigation.NavigateTo(details.FindAll("a").Single(link => link.TextContent.Trim() == antagonist.Name).GetAttribute("href")!);
        details.Render(parameters => parameters.Add(page => page.Id, antagonist.Id));
        details.Instance.Should().BeSameAs(instance);
        var second = await requests.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        second.Id.Should().Be(antagonist.Id);
        details.Markup.Should().NotContain(client.Muscle.LatinName!);
        second.Completion.SetResult(antagonist);
        details.WaitForAssertion(() => details.Markup.Should().Contain(antagonist.LatinName).And.Contain("ElbowExtension")
            .And.NotContain(client.Muscle.LatinName!));
        await Button(details, "Edit").ClickAsync();
        navigation.Uri.Should().EndWith(ManagementRoutes.Muscle.GetEdit(antagonist.Id));
    }

    [Fact]
    public async Task Details_WhenDeletionCancelledOrFails_ShouldStayOnDetailUntilSuccess()
    {
        var dialogs = Render<MudDialogProvider>();
        var navigation = Services.GetRequiredService<NavigationManager>();
        var route = ManagementRoutes.Muscle.GetDetails(client.Muscle.Id);
        navigation.NavigateTo(route);
        var details = Render<MuscleDetails>(parameters => parameters.Add(page => page.Id, client.Muscle.Id));
        details.WaitForAssertion(() => details.Markup.Should().Contain(client.Muscle.Name));

        var deleting = Button(details, "Delete").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain(client.Muscle.Name));
        await Button(dialogs, "Cancel").ClickAsync();
        await deleting;
        client.DeleteCount.Should().Be(0);
        navigation.Uri.Should().EndWith(route);

        client.FailDelete = true;
        deleting = Button(details, "Delete").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm deletion"));
        await Button(dialogs, "Delete").ClickAsync();
        await deleting;
        var state = Services.GetRequiredService<IState<MuscleState>>();
        details.WaitForAssertion(() => state.Value.DeletionOperations[client.Muscle.Id].ErrorMessage.Should().NotBeNull());
        navigation.Uri.Should().EndWith(route);
        details.Markup.Should().Contain(client.Muscle.LatinName);

        client.FailDelete = false;
        deleting = Button(details, "Delete").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm deletion"));
        await Button(dialogs, "Delete").ClickAsync();
        await deleting;
        details.WaitForAssertion(() => navigation.Uri.Should().EndWith(ManagementRoutes.Muscle.List));
        client.DeleteCount.Should().Be(2);
    }

    private static AngleSharp.Dom.IElement Button<T>(IRenderedComponent<T> component, string text) where T : IComponent =>
        component.FindAll("button").Single(button => button.TextContent.Trim() == text);

    private sealed class MuscleClient : IManagementMusclesClient
    {
        public Task<MuscleImportPreviewResultDTO> PreviewMuscleImportAsync(MuscleImportPreviewDTO? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<MuscleImportBatchResultDTO> ExecuteMuscleImportAsync(MuscleImportExecuteDTO? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FileResponse> ExportMuscleAsync(EntityExportDTO? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public MuscleGetDTO Muscle { get; } = new()
        {
            Id = Guid.NewGuid(), Name = "Biceps", LatinName = "Biceps brachii", BodySection = BodySection.UpperBody,
            Description = new() { Content = "Elbow flexor" },
            Functions = [new() { Function = MuscleFunction.ElbowFlexion, Role = MuscleFunctionRole.Primary }],
            Antagonists = [], Aliases = []
        };

        public MusclePostDTO? Created { get; private set; }
        public MusclePutDTO? Updated { get; private set; }
        public bool FailDelete { get; set; }
        public int DeleteCount { get; private set; }
        public Func<Guid, CancellationToken, Task<MuscleGetDTO>>? DetailLoader { get; set; }
        public List<MuscleGetDTO> ExtraMuscles { get; } = [];

        public Task<ICollection<MuscleGetDTO>> GetAllMusclesAsync(Language? language = null, CancellationToken cancellationToken = default) =>
            Task.FromResult<ICollection<MuscleGetDTO>>([Muscle, ..ExtraMuscles]);

        public Task<MuscleGetDTO> GetMuscleAsync(Guid id, Language? language = null, CancellationToken cancellationToken = default) =>
            DetailLoader?.Invoke(id, cancellationToken) ?? Task.FromResult(Muscle);

        public Task<MuscleGetDTO> CreateMuscleAsync(MusclePostDTO? body = null, CancellationToken cancellationToken = default)
        {
            Created = body;
            return Task.FromResult(Muscle);
        }

        public Task<MuscleGetDTO> UpdateMuscleAsync(Guid id, MusclePutDTO? body = null, CancellationToken cancellationToken = default)
        {
            Updated = body;
            return Task.FromResult(new MuscleGetDTO
            {
                Id = id, Name = body!.Name!, LatinName = body.LatinName, BodySection = body.BodySection ?? Muscle.BodySection,
                Description = Muscle.Description,
                Functions = body.Functions!.Select(item => new MuscleFunctionGetDTO { Function = item.Function, Role = item.Role }).ToArray(),
                Antagonists = body.AntagonistIds is null ? Muscle.Antagonists :
                    ExtraMuscles.Where(item => body.AntagonistIds.Contains(item.Id))
                        .Select(item => new MuscleSummaryDTO { Id = item.Id, Name = item.Name, LatinName = item.LatinName }).ToArray(),
                Aliases = Muscle.Aliases
            });
        }

        public Task DeleteMuscleAsync(Guid id, CancellationToken cancellationToken = default)
        {
            DeleteCount++;
            return FailDelete ? Task.FromException(new InvalidOperationException("Test failure")) : Task.CompletedTask;
        }

        public Task<ICollection<MuscleGetDTO>> GetMusclesByFunctionsAsync(IEnumerable<MuscleFunction>? functions = null,
            IEnumerable<MuscleFunctionRole>? roles = null, MuscleFunctionMatchMode? matchMode = null, Language? language = null,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<MuscleGetDTO> AddAntagonistAsync(Guid id, Guid antagonistId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<MuscleGetDTO> RemoveAntagonistAsync(Guid id, Guid antagonistId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<MuscleGetDTO> UpdateAntagonistsAsync(Guid id, MuscleAntagonistsPutDTO? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
