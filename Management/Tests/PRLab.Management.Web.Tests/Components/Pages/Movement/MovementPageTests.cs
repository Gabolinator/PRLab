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
using PRLab.Management.Web.Components.Forms.Movement;
using PRLab.Management.Web.Components.Pages.Equipment;
using PRLab.Management.Web.Components.Pages.Movement;
using PRLab.Management.Web.Components.Pages.MovementCategory;
using PRLab.Management.Web.Components.Pages.Muscle;
using PRLab.Management.Web.Models.Forms.Movement;
using PRLab.Management.Web.Modularity;
using PRLab.Management.Web.Store.Movement;
using PRLab.Management.Web.Tests.Components.Pages.Equipment;

namespace PRLab.Management.Web.Tests.Components.Pages.Movement;

public sealed class MovementPageTests : BunitContext, IAsyncLifetime
{
    private readonly CategoryClient categories = new();
    private readonly MuscleClient muscles = new();
    private readonly EquipmentClient equipment = new();
    private readonly MovementClient client;
    private readonly VisibilityClientProbe visibility = new();

    public MovementPageTests()
    {
        client = new MovementClient(categories.Category, muscles.Muscle, equipment.Equipment);
        Services.AddMudServices();
        Services.AddManagementStore();
        Services.AddSingleton<IManagementMovementsClient>(client);
        Services.AddSingleton<IManagementMovementCategoriesClient>(categories);
        Services.AddSingleton<IManagementMusclesClient>(muscles);
        Services.AddSingleton<IManagementEquipmentClient>(equipment);
        Services.AddSingleton<IManagementVisibilityClient>(visibility);
        Services.AddSingleton<IAppLogger>(new PRLabLogger("Movement tests"));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    async Task IAsyncLifetime.InitializeAsync()
    {
        await Services.GetRequiredService<IStore>().InitializeAsync();
        Render<MudPopoverProvider>();
    }

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    [Fact]
    public async Task List_ShouldSupportSelectionVisibilityExportAndConfirmedDeletion()
    {
        var dialogs = Render<MudDialogProvider>();
        var page = Render<MovementPage>();
        page.WaitForAssertion(() => page.Find("tbody").TextContent.Should().Contain(client.Movement.Name));
        var navigation = Services.GetRequiredService<NavigationManager>();
        await page.Find("tbody tr").ClickAsync();
        navigation.Uri.Should().EndWith(ManagementRoutes.Movement.GetDetails(client.Movement.Id));
        navigation.NavigateTo(ManagementRoutes.Movement.List);
        await page.Find("button[aria-label='View']").ClickAsync();
        navigation.Uri.Should().EndWith(ManagementRoutes.Movement.GetDetails(client.Movement.Id));
        navigation.NavigateTo(ManagementRoutes.Movement.List);
        Button(page, "Export").HasAttribute("disabled").Should().BeTrue();
        await page.Find("thead input[type='checkbox']").ChangeAsync(new ChangeEventArgs { Value = true });
        var exporting = Button(page, "Export (1)").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Not implemented").And.Contain("Export functionality"));
        await Button(dialogs, "Close").ClickAsync();
        await exporting;

        await page.InvokeAsync(() => page.FindComponent<MudSelect<VisibilityScope?>>().Instance.ValueChanged.InvokeAsync(VisibilityScope.Public));
        var request = await visibility.NextAsync();
        request.EntityType.Should().Be(EntityType.Movement);
        request.Id.Should().Be(client.Movement.Id);
        request.Completion.SetResult();
        page.WaitForAssertion(() => Services.GetRequiredService<IState<MovementState>>().Value.Items.Single().Visibility.Should().Be(VisibilityScope.Public));

        var deleting = page.Find("button[aria-label='Delete']").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain(client.Movement.Name));
        client.DeleteCount.Should().Be(0);
        await Button(dialogs, "Cancel").ClickAsync();
        await deleting;
        client.DeleteCount.Should().Be(0);
        deleting = page.Find("button[aria-label='Delete']").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm deletion"));
        await Button(dialogs, "Delete").ClickAsync();
        await deleting;
        page.WaitForAssertion(() => Services.GetRequiredService<IState<MovementState>>().Value.Items.Should().BeEmpty());
        client.DeleteCount.Should().Be(1);
    }

    [Fact]
    public async Task Create_AndEdit_ShouldSubmitThroughGeneratedClientOnlyAfterValidationAndConfirmation()
    {
        var dialogs = Render<MudDialogProvider>();
        var create = Render<MovementCreate>();
        var form = create.FindComponent<MovementForm>();
        await create.Find("form").SubmitAsync();
        client.Created.Should().BeNull();
        await form.FindComponents<MudTextField<string>>().First(field => field.Instance.Label == "Name").Find("input").InputAsync(new ChangeEventArgs { Value = "New movement" });
        var picker = form.FindComponents<MudAutocomplete<MovementReference>>().Single(field => field.Instance.Label == "Category");
        create.WaitForAssertion(() => picker.Instance.Disabled.Should().BeFalse());
        var options = await picker.Instance.SearchFunc!("Strength", default)!;
        await form.InvokeAsync(() => picker.Instance.SelectOptionAsync(options.Single()));
        await create.Find("form").SubmitAsync();
        create.WaitForAssertion(() => client.Created.Should().NotBeNull());
        client.Created!.MovementCategoryId.Should().Be(categories.Category.Id);
        client.Created.Name.Should().Be("New movement");

        var edit = Render<MovementEdit>(parameters => parameters.Add(page => page.Id, client.Movement.Id));
        edit.WaitForAssertion(() => edit.FindComponents<MovementForm>().Should().ContainSingle());
        var editForm = edit.FindComponent<MovementForm>();
        var name = editForm.FindComponents<MudTextField<string>>().First(field => field.Instance.Label == "Name");
        await name.Find("input").InputAsync(new ChangeEventArgs { Value = "Updated movement" });
        var submitting = edit.Find("form").SubmitAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm update"));
        client.Updated.Should().BeNull();
        await Button(dialogs, "Cancel").ClickAsync();
        await submitting;
        editForm.Instance.Model.Name.Should().Be("Updated movement");
        client.Updated.Should().BeNull();

        submitting = edit.Find("form").SubmitAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm update"));
        await Button(dialogs, "Save changes").ClickAsync();
        await submitting;
        edit.WaitForAssertion(() => client.Updated.Should().NotBeNull());
        client.Updated!.Muscles.Should().ContainSingle().Which.Role.Should().Be(MuscleRole.Stabilizer);
        client.Updated.EquipmentRequirements.Should().ContainSingle().Which.EquipmentIds.Should().ContainSingle();
    }

    [Fact]
    public async Task Details_WhenManagingExecutionPositions_ShouldRefreshAndConfirmMutations()
    {
        var dialogs = Render<MudDialogProvider>();
        var page = Render<MovementDetails>(parameters => parameters.Add(item => item.Id, client.Movement.Id));
        page.WaitForAssertion(() => page.FindComponents<MovementExecutionPositions>().Should().ContainSingle());
        await Button(page, "Add execution position").ClickAsync();
        var fields = page.FindComponent<MovementPositionFields>();
        await fields.Find("input[type='text']").InputAsync(new ChangeEventArgs { Value = "Bottom" });
        await Button(page, "Save").ClickAsync();
        page.WaitForAssertion(() => page.Markup.Should().Contain("Bottom"));
        client.PositionWrites.Should().Be(1);
        await page.Find("button[aria-label='Edit Bottom']").ClickAsync();
        fields = page.FindComponent<MovementPositionFields>();
        await fields.Find("input[type='text']").InputAsync(new ChangeEventArgs { Value = "Bottom position" });
        var saving = Button(page, "Save").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm update"));
        await Button(dialogs, "Cancel").ClickAsync();
        await saving;
        client.PositionWrites.Should().Be(1);
        fields.Instance.Model.Name.Should().Be("Bottom position");
        saving = Button(page, "Save").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm update"));
        await Button(dialogs, "Save changes").ClickAsync();
        await saving;
        page.WaitForAssertion(() => page.Find("button[aria-label='Edit Bottom position']").Should().NotBeNull());
        client.PositionWrites.Should().Be(2);
    }

    [Fact]
    public void Details_RelationshipLinks_ShouldReturnToOriginatingMovement()
    {
        var page = Render<MovementDetails>(parameters => parameters.Add(item => item.Id, client.Movement.Id));
        page.WaitForAssertion(() => page.Markup.Should().Contain(client.Movement.Name));
        var movementRoute = ManagementRoutes.Movement.GetDetails(client.Movement.Id);
        var navigation = Services.GetRequiredService<NavigationManager>();

        string Link(string name) => page.FindAll("a").Single(anchor => anchor.TextContent.Trim() == name).GetAttribute("href")!;
        var categoryLink = Link(categories.Category.Name);
        var muscleLink = Link(muscles.Muscle.Name);
        var equipmentLink = Link(equipment.Equipment.Name);
        categoryLink.Should().Be(ManagementRoutes.Movement.WithOrigin(ManagementRoutes.MovementCategory.GetDetails(categories.Category.Id), client.Movement.Id));
        muscleLink.Should().Be(ManagementRoutes.Movement.WithOrigin(ManagementRoutes.Muscle.GetDetails(muscles.Muscle.Id), client.Movement.Id));
        equipmentLink.Should().Be(ManagementRoutes.Movement.WithOrigin(ManagementRoutes.Equipment.GetDetails(equipment.Equipment.Id), client.Movement.Id));

        navigation.NavigateTo(categoryLink);
        var category = Render<MovementCategoryDetails>(parameters => parameters.Add(item => item.Id, categories.Category.Id));
        category.WaitForAssertion(() => BackLink(category).Should().Be(movementRoute));
        navigation.NavigateTo(muscleLink);
        var muscle = Render<MuscleDetails>(parameters => parameters.Add(item => item.Id, muscles.Muscle.Id));
        muscle.WaitForAssertion(() => BackLink(muscle).Should().Be(movementRoute));
        navigation.NavigateTo(equipmentLink);
        var equipmentPage = Render<EquipmentDetails>(parameters => parameters.Add(item => item.Id, equipment.Equipment.Id));
        equipmentPage.WaitForAssertion(() => BackLink(equipmentPage).Should().Be(movementRoute));
    }

    private static AngleSharp.Dom.IElement Button<T>(IRenderedComponent<T> component, string text) where T : IComponent =>
        component.FindAll("button").Single(button => button.TextContent.Trim() == text);

    private static string? BackLink<T>(IRenderedComponent<T> component) where T : IComponent =>
        component.FindAll("a").Single(anchor => anchor.TextContent.Trim() == "Back").GetAttribute("href");

    private sealed class MovementClient(MovementCategoryGetDTO category, MuscleGetDTO muscle, EquipmentGetDTO equipment)
        : ManagementMovementsClient(new HttpClient())
    {
        public MovementGetDTO Movement { get; } = new()
        {
            Id = Guid.NewGuid(), Name = "Squat", Description = new() { Content = "Squat description" },
            Category = new() { Id = category.Id, Name = category.Name }, Visibility = VisibilityScope.Private,
            DefaultWorkTargetType = WorkTargetType.Repetitions, AllowedWorkTargetTypes = [WorkTargetType.Repetitions],
            StabilizerMuscles = [new() { Id = muscle.Id, Name = muscle.Name }],
            EquipmentRequirements = [new() { GroupKey = "bar", Kind = EquipmentRequirementKind.RequiredGroup,
                Options = [new() { Id = equipment.Id, Name = equipment.Name }] }],
            PrimaryMuscles = [], SecondaryMuscles = [], Aliases = [], Patterns = [], AllowedLoadTargetTypes = [],
            ExecutionPositions = [], DefaultExecutionPositions = [], Variants = []
        };
        public MovementPostDTO? Created { get; private set; }
        public MovementPutDTO? Updated { get; private set; }
        public int DeleteCount { get; private set; }
        public int PositionWrites { get; private set; }

        public override Task<ICollection<MovementGetDTO>> GetAllMovementsAsync(Language? language = null, CancellationToken cancellationToken = default) =>
            Task.FromResult<ICollection<MovementGetDTO>>([Movement]);
        public override Task<MovementGetDTO> GetMovementAsync(Guid id, Language? language = null, CancellationToken cancellationToken = default) => Task.FromResult(Movement);
        public override Task<MovementGetDTO> CreateMovementAsync(MovementPostDTO? body = null, CancellationToken cancellationToken = default)
        {
            Created = body;
            return Task.FromResult(Movement);
        }
        public override Task<MovementGetDTO> UpdateMovementAsync(Guid id, MovementPutDTO? body = null, CancellationToken cancellationToken = default)
        {
            Updated = body;
            return Task.FromResult(Movement);
        }
        public override Task DeleteMovementAsync(Guid id, CancellationToken cancellationToken = default)
        {
            DeleteCount++;
            return Task.CompletedTask;
        }
        public override Task<MovementExecutionPositionGetDTO> CreateExecutionPositionAsync(Guid id, MovementExecutionPositionWriteDTO? body = null, CancellationToken cancellationToken = default)
        {
            PositionWrites++;
            var position = new MovementExecutionPositionGetDTO { Id = Guid.NewGuid(), Name = body!.Name,
                PositionType = body.PositionType, SupportsPause = body.SupportsPause, SupportsIsometricHold = body.SupportsIsometricHold };
            Movement.ExecutionPositions = [..Movement.ExecutionPositions, position];
            return Task.FromResult(position);
        }
        public override Task<MovementExecutionPositionGetDTO> UpdateExecutionPositionAsync(Guid id, Guid positionId, MovementExecutionPositionWriteDTO? body = null, CancellationToken cancellationToken = default)
        {
            PositionWrites++;
            var position = new MovementExecutionPositionGetDTO { Id = positionId, Name = body!.Name,
                PositionType = body.PositionType, SupportsPause = body.SupportsPause, SupportsIsometricHold = body.SupportsIsometricHold };
            Movement.ExecutionPositions = [..Movement.ExecutionPositions.Where(item => item.Id != positionId), position];
            return Task.FromResult(position);
        }
    }

    private sealed class CategoryClient : ManagementMovementCategoriesClient
    {
        public CategoryClient() : base(new HttpClient()) { }
        public MovementCategoryGetDTO Category { get; } = new() { Id = Guid.NewGuid(), Name = "Strength", Description = new() { Content = "Category" } };
        public override Task<ICollection<MovementCategoryGetDTO>> GetAllMovementCategoriesAsync(Language? language = null, BaseMovementCategory? baseCategory = null, CancellationToken cancellationToken = default) =>
            Task.FromResult<ICollection<MovementCategoryGetDTO>>([Category]);
        public override Task<MovementCategoryGetDTO> GetMovementCategoryAsync(Guid id, Language? language = null, CancellationToken cancellationToken = default) => Task.FromResult(Category);
    }

    private sealed class MuscleClient : ManagementMusclesClient
    {
        public MuscleClient() : base(new HttpClient()) { }
        public MuscleGetDTO Muscle { get; } = new() { Id = Guid.NewGuid(), Name = "Core", Description = new() { Content = "Muscle" }, Functions = [], Antagonists = [], Aliases = [] };
        public override Task<ICollection<MuscleGetDTO>> GetAllMusclesAsync(Language? language = null, CancellationToken cancellationToken = default) =>
            Task.FromResult<ICollection<MuscleGetDTO>>([Muscle]);
        public override Task<MuscleGetDTO> GetMuscleAsync(Guid id, Language? language = null, CancellationToken cancellationToken = default) => Task.FromResult(Muscle);
    }

    private sealed class EquipmentClient : ManagementEquipmentClient
    {
        public EquipmentClient() : base(new HttpClient()) { }
        public EquipmentGetDTO Equipment { get; } = new() { Id = Guid.NewGuid(), Name = "Barbell", Descriptor = new() { Content = "Equipment" }, Aliases = [] };
        public override Task<ICollection<EquipmentGetDTO>> GetAllEquipmentsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<ICollection<EquipmentGetDTO>>([Equipment]);
        public override Task<EquipmentGetDTO> GetEquipmentAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(Equipment);
    }
}
