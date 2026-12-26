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
using PRLab.Management.Web.Components.Common;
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
        Services.AddSingleton<IManagementExportsClient>(new ManagementExportsClient(new HttpClient()));
        Services.AddExerciseAndWorkoutTestClients();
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
    public async Task ListImportOpensTheCentralImporterForMovements()
    {
        var page = Render<MovementPage>();
        page.WaitForAssertion(() => page.Find("tbody").TextContent.Should().Contain(client.Movement.Name));
        await Button(page, "Import").ClickAsync();
        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith(
            ManagementRoutes.Import.ForEntity(nameof(EntityType.Movement), ManagementRoutes.Movement.List));
    }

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
        dialogs.WaitForAssertion(() =>
        {
            dialogs.Find(".mud-dialog-title").TextContent.Should().Contain("Export movement");
            dialogs.Find(".mud-dialog input").GetAttribute("value").Should().Be("movements.import.json");
        });
        await Button(dialogs, "Cancel").ClickAsync();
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
        await form.FindAll("button").Last(button => button.TextContent.Trim() == "Add").ClickAsync();
        var positionFields = form.FindComponent<MovementPositionFields>();
        await positionFields.Find("input[type='text']").InputAsync(new ChangeEventArgs { Value = "Top" });
        var pauseCheckbox = positionFields.FindComponents<MudCheckBox<bool>>().Single(box => box.Instance.Label == "Supports pause");
        await pauseCheckbox.Find("input").ChangeAsync(new ChangeEventArgs { Value = true });
        var defaultPause = form.FindComponents<MudSelect<Guid?>>().Single(select => select.Instance.Label == "Default Pause position");
        await form.InvokeAsync(() => defaultPause.Instance.ValueChanged.InvokeAsync(positionFields.Instance.Model.Key));
        await create.Find("form").SubmitAsync();
        create.WaitForAssertion(() => client.Created.Should().NotBeNull());
        client.Created!.MovementCategoryId.Should().Be(categories.Category.Id);
        client.Created.Name.Should().Be("New movement");
        var createdPosition = client.Created.ExecutionPositions.Should().ContainSingle().Which;
        createdPosition.Name.Should().Be("Top");
        createdPosition.SupportsPause.Should().BeTrue();
        var createdDefault = client.Created.DefaultExecutionPositions.Should().ContainSingle().Which;
        createdDefault.Intent.Should().Be(RepPositionExecutionIntent.Pause);
        createdDefault.PositionName.Should().Be("Top");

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
    public async Task Edit_WhenManagingExecutionPositions_ShouldRefreshAndConfirmMutations()
    {
        var dialogs = Render<MudDialogProvider>();
        var page = Render<MovementEdit>(parameters => parameters.Add(item => item.Id, client.Movement.Id));
        page.WaitForAssertion(() => page.FindComponents<MovementExecutionPositions>().Should().ContainSingle());

        await Button(page, "Add execution position").ClickAsync();
        var fields = page.FindComponent<MovementPositionFields>();
        await fields.Find("input[type='text']").InputAsync(new ChangeEventArgs { Value = "Bottom" });
        var pause = fields.FindComponents<MudCheckBox<bool>>().Single(box => box.Instance.Label == "Supports pause");
        await pause.Find("input").ChangeAsync(new ChangeEventArgs { Value = true });
        await Button(page.FindComponent<MovementExecutionPositions>(), "Save").ClickAsync();
        page.WaitForAssertion(() => page.Find("button[aria-label='Edit Bottom']").Should().NotBeNull());
        client.PositionWrites.Should().Be(1);

        await page.Find("button[aria-label='Edit Bottom']").ClickAsync();
        fields = page.FindComponent<MovementPositionFields>();
        await fields.Find("input[type='text']").InputAsync(new ChangeEventArgs { Value = "Bottom position" });
        var saving = Button(page.FindComponent<MovementExecutionPositions>(), "Save").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm update"));
        await Button(dialogs, "Cancel").ClickAsync();
        await saving;
        client.PositionWrites.Should().Be(1);
        fields.Instance.Model.Name.Should().Be("Bottom position");

        saving = Button(page.FindComponent<MovementExecutionPositions>(), "Save").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm update"));
        await Button(dialogs, "Save changes").ClickAsync();
        await saving;
        page.WaitForAssertion(() => page.Find("button[aria-label='Edit Bottom position']").Should().NotBeNull());
        client.PositionWrites.Should().Be(2);

        var positionId = client.Movement.ExecutionPositions.Single().Id;
        var changingDefault = ChangeDefaultPositionAsync(page, positionId);
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm update"));
        client.PositionWrites.Should().Be(2);
        await Button(dialogs, "Save changes").ClickAsync();
        await changingDefault;
        page.WaitForAssertion(() => DefaultPositionSelector(page).Instance.Value.Should().Be(positionId));
        client.Movement.DefaultExecutionPositions.Should().ContainSingle().Which.PositionId.Should().Be(positionId);
        client.PositionWrites.Should().Be(3);

        changingDefault = ChangeDefaultPositionAsync(page, null);
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm update"));
        await Button(dialogs, "Save changes").ClickAsync();
        await changingDefault;
        page.WaitForAssertion(() => DefaultPositionSelector(page).Instance.Value.Should().BeNull());
        client.Movement.DefaultExecutionPositions.Should().BeEmpty();
        client.PositionWrites.Should().Be(4);

        var deleting = page.Find("button[aria-label='Delete Bottom position']").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm deletion"));
        await Button(dialogs, "Delete").ClickAsync();
        await deleting;
        page.WaitForAssertion(() => page.FindAll("button[aria-label='Edit Bottom position']").Should().BeEmpty());
        client.Movement.ExecutionPositions.Should().BeEmpty();
        client.PositionWrites.Should().Be(5);
    }

    [Fact]
    public async Task Details_WhenPositionsExist_ShouldDisplayReadOnlyInformationAndNavigateToEdit()
    {
        var position = new MovementExecutionPositionGetDTO
        {
            Id = Guid.NewGuid(), Name = "Bottom", PositionType = MovementPositionType.Intermediate,
            SupportsPause = true, SupportsIsometricHold = false
        };
        client.Movement.ExecutionPositions = [position];
        client.Movement.DefaultExecutionPositions = [new() { Intent = RepPositionExecutionIntent.Pause, PositionId = position.Id }];
        client.Movement.SupportsPause = true;
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo(ManagementRoutes.Movement.GetDetails(client.Movement.Id));
        var page = Render<MovementDetails>(parameters => parameters.Add(item => item.Id, client.Movement.Id));

        page.WaitForAssertion(() => page.FindComponents<MovementExecutionPositionDetails>().Should().ContainSingle());
        AssertReadOnlyDetails(page);
        var positions = page.FindComponent<MovementExecutionPositionDetails>();
        positions.FindAll("th").Select(cell => cell.TextContent.Trim())
            .Should().Equal("Name", "Position type", "Supports pause", "Supports isometric hold");
        positions.FindAll("tbody td").Select(cell => cell.TextContent.Trim())
            .Should().Equal("Bottom", "Intermediate", "Yes", "No");
        DetailValue(positions, "Supports pause").Should().Contain("Yes");
        DetailValue(positions, "Supports isometric hold").Should().Contain("No");
        DetailValue(positions, "Pause").Should().Contain("Bottom");
        DetailValue(positions, "Isometric hold").Should().Contain("None");
        page.FindComponents<MovementExecutionPositions>().Should().BeEmpty();
        page.FindComponents<MovementPositionFields>().Should().BeEmpty();
        client.PositionWrites.Should().Be(0);

        BackLink(page).Should().Be(ManagementRoutes.Movement.List);
        await Button(page, "Edit").ClickAsync();
        navigation.Uri.Should().EndWith(ManagementRoutes.Movement.GetEdit(client.Movement.Id));
        client.PositionWrites.Should().Be(0);
    }

    [Fact]
    public async Task Details_WhenDeleting_ShouldRequireConfirmationAndReturnToListOnlyOnSuccess()
    {
        var dialogs = Render<MudDialogProvider>();
        var navigation = Services.GetRequiredService<NavigationManager>();
        var detailsRoute = ManagementRoutes.Movement.GetDetails(client.Movement.Id);
        navigation.NavigateTo(detailsRoute);
        var page = Render<MovementDetails>(parameters => parameters.Add(item => item.Id, client.Movement.Id));
        page.WaitForAssertion(() => page.FindComponents<MovementExecutionPositionDetails>().Should().ContainSingle());

        var deleting = Button(page, "Delete").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm deletion").And.Contain(client.Movement.Name));
        await Button(dialogs, "Cancel").ClickAsync();
        await deleting;
        client.DeleteCount.Should().Be(0);
        navigation.Uri.Should().EndWith(detailsRoute);
        AssertReadOnlyDetails(page);

        deleting = Button(page, "Delete").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm deletion"));
        await Button(dialogs, "Delete").ClickAsync();
        await deleting;
        page.WaitForAssertion(() => navigation.Uri.Should().EndWith(ManagementRoutes.Movement.List));
        client.DeleteCount.Should().Be(1);
    }

    [Fact]
    public void Details_RelationshipLinks_ShouldReturnToOriginatingMovement()
    {
        var page = Render<MovementDetails>(parameters => parameters.Add(item => item.Id, client.Movement.Id));
        page.WaitForAssertion(() => page.Markup.Should().Contain(client.Movement.Name));
        AssertReadOnlyDetails(page);
        DetailValue(page, "Aliases").Should().Contain("None");
        DetailValue(page, "Allowed load targets").Should().Contain("None");
        DetailValue(page, "Patterns").Should().Contain("None");
        var positions = page.FindComponent<MovementExecutionPositionDetails>();
        positions.FindAll("table").Should().BeEmpty();
        positions.Markup.Should().Contain("Execution positions").And.Contain("None");
        DetailValue(positions, "Pause").Should().Contain("None");
        DetailValue(positions, "Isometric hold").Should().Contain("None");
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
        categories.Category.Description.Content = "";
        var category = Render<MovementCategoryDetails>(parameters => parameters.Add(item => item.Id, categories.Category.Id));
        category.WaitForAssertion(() => BackLink(category).Should().Be(movementRoute));
        AssertReadOnlyDetails(category);
        DetailValue(category, "Description").Should().Contain("None");
        navigation.NavigateTo(muscleLink);
        var muscle = Render<MuscleDetails>(parameters => parameters.Add(item => item.Id, muscles.Muscle.Id));
        muscle.WaitForAssertion(() => BackLink(muscle).Should().Be(movementRoute));
        AssertReadOnlyDetails(muscle);
        DetailValue(muscle, "Latin name").Should().Contain("None");
        DetailValue(muscle, "Aliases").Should().Contain("None");
        navigation.NavigateTo(equipmentLink);
        var equipmentPage = Render<EquipmentDetails>(parameters => parameters.Add(item => item.Id, equipment.Equipment.Id));
        equipmentPage.WaitForAssertion(() => BackLink(equipmentPage).Should().Be(movementRoute));
        AssertReadOnlyDetails(equipmentPage);
        DetailValue(equipmentPage, "Aliases").Should().Contain("None");
    }

    private static IRenderedComponent<MudSelect<Guid?>> DefaultPositionSelector(IRenderedComponent<MovementEdit> page) =>
        page.FindComponent<MovementExecutionPositions>().FindComponents<MudSelect<Guid?>>()
            .Single(select => select.Instance.Label == nameof(RepPositionExecutionIntent.Pause));

    private static Task ChangeDefaultPositionAsync(IRenderedComponent<MovementEdit> page, Guid? positionId) =>
        page.InvokeAsync(() => DefaultPositionSelector(page).Instance.ValueChanged.InvokeAsync(positionId));

    private static void AssertReadOnlyDetails<T>(IRenderedComponent<T> page) where T : IComponent
    {
        page.FindAll("form, input, textarea, select, [contenteditable='true'], [role='combobox'], [role='checkbox']").Should().BeEmpty();
        page.FindAll("button").Select(button => button.TextContent.Trim()).Should().Equal("Edit", "Delete");
        BackLink(page).Should().NotBeNullOrWhiteSpace();
    }

    private static string DetailValue<T>(IRenderedComponent<T> page, string label) where T : class, IComponent =>
        page.FindComponents<PRLabDetailValue>().Single(value => value.Instance.Label == label).Find("p").TextContent;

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
        public override Task SetDefaultExecutionPositionAsync(Guid id, RepPositionExecutionIntent intent,
            MovementDefaultExecutionPositionPutDTO? body = null, CancellationToken cancellationToken = default)
        {
            PositionWrites++;
            Movement.DefaultExecutionPositions =
                [..Movement.DefaultExecutionPositions.Where(item => item.Intent != intent), new() { Intent = intent, PositionId = body!.PositionId }];
            return Task.CompletedTask;
        }

        public override Task ClearDefaultExecutionPositionAsync(Guid id, RepPositionExecutionIntent intent, CancellationToken cancellationToken = default)
        {
            PositionWrites++;
            Movement.DefaultExecutionPositions = [..Movement.DefaultExecutionPositions.Where(item => item.Intent != intent)];
            return Task.CompletedTask;
        }

        public override Task DeleteExecutionPositionAsync(Guid id, Guid positionId, CancellationToken cancellationToken = default)
        {
            PositionWrites++;
            Movement.ExecutionPositions = [..Movement.ExecutionPositions.Where(item => item.Id != positionId)];
            return Task.CompletedTask;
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
