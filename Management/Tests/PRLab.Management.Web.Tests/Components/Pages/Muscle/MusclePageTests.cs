using Bunit;
using FluentAssertions;
using Fluxor;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Components.Forms.Muscle;
using PRLab.Management.Web.Components.Pages.Muscle;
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
        cut.WaitForAssertion(() => Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith(ManagementRoutes.Muscle.List));
    }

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
        state.Value.Muscles.Should().ContainSingle();

        client.FailDelete = false;
        deleting = list.Find("button[aria-label='Delete']").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm deletion"));
        await Button(dialogs, "Delete").ClickAsync();
        await deleting;
        list.WaitForAssertion(() => state.Value.Muscles.Should().BeEmpty());
        state.Value.MuscleDetails.Should().BeNull();
        client.DeleteCount.Should().Be(2);
    }

    private static IRenderedComponent<MudTextField<string>> Field(IRenderedComponent<MuscleForm> form, string label) =>
        form.FindComponents<MudTextField<string>>().Single(field => field.Instance.Label == label);

    private static AngleSharp.Dom.IElement Button<T>(IRenderedComponent<T> component, string text) where T : IComponent =>
        component.FindAll("button").Single(button => button.TextContent.Trim() == text);

    private sealed class MuscleClient : IManagementMusclesClient
    {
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

        public Task<ICollection<MuscleGetDTO>> GetAllMusclesAsync(Language? language = null, CancellationToken cancellationToken = default) =>
            Task.FromResult<ICollection<MuscleGetDTO>>([Muscle]);

        public Task<MuscleGetDTO> GetMuscleAsync(Guid id, Language? language = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(Muscle);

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
                Antagonists = Muscle.Antagonists, Aliases = Muscle.Aliases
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
