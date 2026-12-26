using System.Net;
using System.Text;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Fluxor;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using MudBlazor.Services;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Components.Common.Import;
using PRLab.Management.Web.Components.Pages.Import;
using PRLab.Management.Web.Models.Import;
using PRLab.Management.Web.Modularity;
using PRLab.Management.Web.Store.Import;

namespace PRLab.Management.Web.Tests.Components.Pages;

public sealed class ImportPageTests : BunitContext, IAsyncLifetime
{
    private readonly MuscleImportHttpHandler muscleHandler = new();
    private readonly MovementImportHttpHandler movementHandler = new();
    private readonly WorkoutImportHttpHandler workoutHandler = new();
    private readonly ExerciseImportHttpHandler exerciseHandler = new();
    private readonly ImportHttpHandler handler = new();
    private readonly CategoryImportHttpHandler categoryHandler = new();

    public ImportPageTests()
    {
        Services.AddMudServices();
        Services.AddManagementStore();
        Services.AddSingleton<IManagementExportsClient>(new ManagementExportsClient(new HttpClient()));
        Services.AddManagementImport();
        Services.AddExerciseAndWorkoutTestClients();
        Services.AddSingleton<IManagementWorkoutsClient>(new ManagementWorkoutsClient(new HttpClient(workoutHandler) { BaseAddress = new Uri("http://localhost") }));
        Services.AddSingleton<IManagementExercisesClient>(new ManagementExercisesClient(new HttpClient(exerciseHandler) { BaseAddress = new Uri("http://localhost") }));
        Services.AddSingleton<IManagementEquipmentClient>(new ManagementEquipmentClient(new HttpClient(handler) { BaseAddress = new Uri("http://localhost") }));
        Services.AddSingleton<IManagementMovementsClient>(new ManagementMovementsClient(new HttpClient(movementHandler) { BaseAddress = new Uri("http://localhost") }));
        Services.AddSingleton<IManagementMusclesClient>(new ManagementMusclesClient(new HttpClient(muscleHandler) { BaseAddress = new Uri("http://localhost") }));
        Services.AddSingleton<IManagementMovementCategoriesClient>(new ManagementMovementCategoriesClient(new HttpClient(categoryHandler) { BaseAddress = new Uri("http://localhost") }));
        Services.AddSingleton<IManagementVisibilityClient>(new ManagementVisibilityClient(new HttpClient()));
        Services.AddSingleton<IAppLogger>(new PRLabLogger("Import page tests"));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;
    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    [Theory]
    [InlineData(EntityImportMode.RespectDocumentOperations)]
    [InlineData(EntityImportMode.FullReseed)]
    public async Task PreviewAndConfirmSelectedEquipmentThroughGeneratedClient(EntityImportMode mode)
    {
        await Services.GetRequiredService<IStore>().InitializeAsync();
        Render<MudPopoverProvider>();
        var dialogs = Render<MudDialogProvider>();
        var page = Render<ImportPage>();
        await page.InvokeAsync(() => page.FindComponent<PRLabImportConfiguration>().Instance.ModeChanged.InvokeAsync(mode));
        const string json = "[]";
        page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText(json, "equipment.import.json"));
        page.WaitForAssertion(() => page.Markup.Should().Contain("equipment.import.json"));
        await page.FindAll("button").Single(button => button.TextContent.Trim() == "Preview").ClickAsync();
        page.WaitForAssertion(() => page.Find("tbody").TextContent.Should().Contain("Barbell").And.Contain("Bench"));
        var state = Services.GetRequiredService<IState<EntityImportState>>();
        state.Value.SelectedIds.Should().Equal("barbell");
        var confirming = page.FindAll("button").Single(button => button.TextContent.Trim() == "Import (1)").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Find(".mud-dialog").TextContent.Should().Contain("Import 1 selected entries?"));
        await dialogs.FindAll("button").Single(button => button.TextContent.Trim() == "Import").ClickAsync();
        if (mode == EntityImportMode.FullReseed)
        {
            dialogs.WaitForAssertion(() => dialogs.Find(".mud-dialog").TextContent.Should().Contain("Full reseed ignores supplied identifiers"));
            handler.Executed.Should().BeNull();
            await dialogs.FindAll("button").Single(button => button.TextContent.Trim() == "Confirm full reseed").ClickAsync();
        }
        await confirming;
        page.WaitForAssertion(() => page.Markup.Should().Contain("Import completed.").And.Contain("Export (1)"));
        handler.Executed!.SelectedItemIds.Should().Equal("barbell");
        handler.Executed.Json.Should().Be(json);
        handler.Executed.Mode.Should().Be(mode);
        state.Value.Batch!.ExportableIds.Should().Equal(handler.Id);
        var exporting = page.FindAll("button").Single(button => button.TextContent.Trim() == "Export (1)").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Find(".mud-dialog input").GetAttribute("value").Should().Be("equipment.import.json"));
        await dialogs.FindAll(".mud-dialog button").Single(button => button.TextContent.Trim() == "Cancel").ClickAsync();
        await exporting;
    }

    [Fact]
    public async Task MovementCategoryUsesSharedPageSelectionExecutionRefreshAndExport()
    {
        await Services.GetRequiredService<IStore>().InitializeAsync();
        Render<MudPopoverProvider>();
        var dialogs = Render<MudDialogProvider>();
        var page = Render<ImportPage>();
        await page.InvokeAsync(() => page.FindComponent<MudSelect<EntityType?>>().Instance.ValueChanged.InvokeAsync(EntityType.MovementCategory));
        page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("[]", "movement-categories.import.json"));
        page.WaitForAssertion(() => page.Markup.Should().Contain("movement-categories.import.json"));
        await page.FindAll("button").Single(button => button.TextContent.Trim() == "Preview").ClickAsync();
        page.WaitForAssertion(() => page.Find("tbody").TextContent.Should().Contain("Strength").And.Contain("Mobility"));
        var state = Services.GetRequiredService<IState<EntityImportState>>();
        state.Value.SelectedIds.Should().Equal("strength");
        state.Value.Preview!.Items[0].Resolved.Should().Contain(property => property.Name == "Base category" && property.Value == "Resistance");
        var confirming = page.FindAll("button").Single(button => button.TextContent.Trim() == "Import (1)").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Find(".mud-dialog").TextContent.Should().Contain("Import 1 selected entries?"));
        await dialogs.FindAll("button").Single(button => button.TextContent.Trim() == "Import").ClickAsync();
        await confirming;
        page.WaitForAssertion(() => page.Markup.Should().Contain("Import completed.").And.Contain("Export (1)"));
        categoryHandler.Executed!.SelectedItemIds.Should().Equal("strength");
        state.Value.Batch!.ExportableIds.Should().Equal(categoryHandler.Id);
        await categoryHandler.Refreshed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var exporting = page.FindAll("button").Single(button => button.TextContent.Trim() == "Export (1)").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Find(".mud-dialog input").GetAttribute("value").Should().Be("movement-categories.import.json"));
        await dialogs.FindAll(".mud-dialog button").Single(button => button.TextContent.Trim() == "Cancel").ClickAsync();
        await exporting;
    }

    private sealed class CategoryImportHttpHandler : HttpMessageHandler
    {
        public Guid Id { get; } = Guid.NewGuid();
        public MovementCategoryImportExecuteDTO? Executed { get; private set; }
        public TaskCompletionSource Refreshed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var valid = new MovementCategoryImportEntryDTO
            {
                ItemId = "strength", SourceJson = "{}", Status = ImportItemStatus.Create, ChangedFields = [], Errors = [],
                Resolved = new MovementCategoryImportValuesDTO { Id = Id, Name = "Strength", NameKey = "strength", BaseMovementCategory = BaseMovementCategory.Resistance, Translations = [] }
            };
            var invalid = new MovementCategoryImportEntryDTO
            {
                ItemId = "mobility", SourceJson = "{}", Status = ImportItemStatus.Invalid, ChangedFields = [], Errors = ["Invalid category"],
                Input = new MovementCategoryImportValuesDTO { Name = "Mobility", NameKey = "mobility", Translations = [] }
            };
            object result;
            if (request.RequestUri!.AbsolutePath.EndsWith("/preview"))
            {
                result = new MovementCategoryImportPreviewResultDTO { Items = [valid, invalid], Errors = [] };
            }
            else if (request.RequestUri.AbsolutePath.EndsWith("/execute"))
            {
                Executed = JsonSerializer.Deserialize<MovementCategoryImportExecuteDTO>(await request.Content!.ReadAsStringAsync(cancellationToken));
                invalid.Status = ImportItemStatus.NotSelected;
                result = new MovementCategoryImportBatchResultDTO { Items = [valid, invalid], Committed = true, Errors = [] };
            }
            else
            {
                Refreshed.TrySetResult();
                result = Array.Empty<MovementCategoryGetDTO>();
            }
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(result), Encoding.UTF8, "application/json") };
        }
    }

    [Fact]
    public async Task MuscleUsesSharedPageSelectionExecutionRefreshAndExport()
    {
        await Services.GetRequiredService<IStore>().InitializeAsync();
        Render<MudPopoverProvider>();
        var dialogs = Render<MudDialogProvider>();
        var page = Render<ImportPage>();
        await page.InvokeAsync(() => page.FindComponent<MudSelect<EntityType?>>().Instance.ValueChanged.InvokeAsync(EntityType.Muscle));
        page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("[]", "muscles.import.json"));
        page.WaitForAssertion(() => page.Markup.Should().Contain("muscles.import.json"));
        await page.FindAll("button").Single(button => button.TextContent.Trim() == "Preview").ClickAsync();
        page.WaitForAssertion(() => page.Find("tbody").TextContent.Should().Contain("Strength").And.Contain("Mobility"));
        var state = Services.GetRequiredService<IState<EntityImportState>>();
        state.Value.SelectedIds.Should().Equal("strength");
        state.Value.Preview!.Items[0].Resolved.Should().Contain(property => property.Name == "Antagonists" && property.Value == "Antagonist");
        var confirming = page.FindAll("button").Single(button => button.TextContent.Trim() == "Import (1)").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Find(".mud-dialog").TextContent.Should().Contain("Import 1 selected entries?"));
        await dialogs.FindAll("button").Single(button => button.TextContent.Trim() == "Import").ClickAsync();
        await confirming;
        page.WaitForAssertion(() => page.Markup.Should().Contain("Import completed.").And.Contain("Export (1)"));
        muscleHandler.Executed!.SelectedItemIds.Should().Equal("strength");
        state.Value.Batch!.ExportableIds.Should().Equal(muscleHandler.Id);
        await muscleHandler.Refreshed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var exporting = page.FindAll("button").Single(button => button.TextContent.Trim() == "Export (1)").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Find(".mud-dialog input").GetAttribute("value").Should().Be("muscles.import.json"));
        await dialogs.FindAll(".mud-dialog button").Single(button => button.TextContent.Trim() == "Cancel").ClickAsync();
        await exporting;
    }

    private sealed class MuscleImportHttpHandler : HttpMessageHandler
    {
        public Guid Id { get; } = Guid.NewGuid();
        public MuscleImportExecuteDTO? Executed { get; private set; }
        public TaskCompletionSource Refreshed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var valid = new MuscleImportEntryDTO
            {
                ItemId = "strength", SourceJson = "{}", Status = ImportItemStatus.Create, ChangedFields = [], Errors = [],
                Resolved = new MuscleImportValuesDTO { Id = Id, Name = "Strength", NameKey = "strength", LatinName = "Latin", Aliases = [], Functions = [], Antagonists = ["Antagonist"], Translations = [] }
            };
            var invalid = new MuscleImportEntryDTO
            {
                ItemId = "mobility", SourceJson = "{}", Status = ImportItemStatus.Invalid, ChangedFields = [], Errors = ["Invalid category"],
                Input = new MuscleImportValuesDTO { Name = "Mobility", NameKey = "mobility", Aliases = [], Functions = [], Antagonists = [], Translations = [] }
            };
            object result;
            if (request.RequestUri!.AbsolutePath.EndsWith("/preview"))
            {
                result = new MuscleImportPreviewResultDTO { Items = [valid, invalid], Errors = [] };
            }
            else if (request.RequestUri.AbsolutePath.EndsWith("/execute"))
            {
                Executed = JsonSerializer.Deserialize<MuscleImportExecuteDTO>(await request.Content!.ReadAsStringAsync(cancellationToken));
                invalid.Status = ImportItemStatus.NotSelected;
                result = new MuscleImportBatchResultDTO { Items = [valid, invalid], Committed = true, Errors = [] };
            }
            else
            {
                Refreshed.TrySetResult();
                result = Array.Empty<MuscleGetDTO>();
            }
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(result), Encoding.UTF8, "application/json") };
        }
    }

    [Fact]
    public async Task MovementUsesSharedPageSelectionExecutionRefreshAndExport()
    {
        await Services.GetRequiredService<IStore>().InitializeAsync();
        Render<MudPopoverProvider>();
        var dialogs = Render<MudDialogProvider>();
        var page = Render<ImportPage>();
        await page.InvokeAsync(() => page.FindComponent<MudSelect<EntityType?>>().Instance.ValueChanged.InvokeAsync(EntityType.Movement));
        page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("[]", "movements.import.json"));
        page.WaitForAssertion(() => page.Markup.Should().Contain("movements.import.json"));
        await page.FindAll("button").Single(button => button.TextContent.Trim() == "Preview").ClickAsync();
        page.WaitForAssertion(() => page.Find("tbody").TextContent.Should().Contain("Strength").And.Contain("Mobility"));
        var state = Services.GetRequiredService<IState<EntityImportState>>();
        state.Value.SelectedIds.Should().Equal("strength");
        state.Value.Preview!.Items[0].Resolved.Should().Contain(property => property.Name == "Variant of" && property.Value == "Parent");
        var confirming = page.FindAll("button").Single(button => button.TextContent.Trim() == "Import (1)").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Find(".mud-dialog").TextContent.Should().Contain("Import 1 selected entries?"));
        await dialogs.FindAll("button").Single(button => button.TextContent.Trim() == "Import").ClickAsync();
        await confirming;
        page.WaitForAssertion(() => page.Markup.Should().Contain("Import completed.").And.Contain("Export (1)"));
        movementHandler.Executed!.SelectedItemIds.Should().Equal("strength");
        state.Value.Batch!.ExportableIds.Should().Equal(movementHandler.Id);
        await movementHandler.Refreshed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var exporting = page.FindAll("button").Single(button => button.TextContent.Trim() == "Export (1)").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Find(".mud-dialog input").GetAttribute("value").Should().Be("movements.import.json"));
        await dialogs.FindAll(".mud-dialog button").Single(button => button.TextContent.Trim() == "Cancel").ClickAsync();
        await exporting;
    }

    private sealed class MovementImportHttpHandler : HttpMessageHandler
    {
        public Guid Id { get; } = Guid.NewGuid();
        public MovementImportExecuteDTO? Executed { get; private set; }
        public TaskCompletionSource Refreshed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var valid = new MovementImportEntryDTO
            {
                ItemId = "strength", SourceJson = "{}", Status = ImportItemStatus.Create, ChangedFields = [], Errors = [],
                Resolved = new MovementImportValuesDTO { Id = Id, Name = "Strength", NameKey = "strength", Category = "Category", Aliases = [], VariantOf = "Parent", Translations = [] }
            };
            var invalid = new MovementImportEntryDTO
            {
                ItemId = "mobility", SourceJson = "{}", Status = ImportItemStatus.Invalid, ChangedFields = [], Errors = ["Invalid category"],
                Input = new MovementImportValuesDTO { Name = "Mobility", NameKey = "mobility", Aliases = [], Translations = [] }
            };
            object result;
            if (request.RequestUri!.AbsolutePath.EndsWith("/preview"))
            {
                result = new MovementImportPreviewResultDTO { Items = [valid, invalid], Errors = [] };
            }
            else if (request.RequestUri.AbsolutePath.EndsWith("/execute"))
            {
                Executed = JsonSerializer.Deserialize<MovementImportExecuteDTO>(await request.Content!.ReadAsStringAsync(cancellationToken));
                invalid.Status = ImportItemStatus.NotSelected;
                result = new MovementImportBatchResultDTO { Items = [valid, invalid], Committed = true, Errors = [] };
            }
            else
            {
                Refreshed.TrySetResult();
                result = Array.Empty<MovementGetDTO>();
            }
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(result), Encoding.UTF8, "application/json") };
        }
    }

    [Fact]
    public async Task ExerciseUsesSharedPageSelectionExecutionRefreshAndExport()
    {
        await Services.GetRequiredService<IStore>().InitializeAsync();
        Render<MudPopoverProvider>();
        var dialogs = Render<MudDialogProvider>();
        var page = Render<ImportPage>();
        await page.InvokeAsync(() => page.FindComponent<MudSelect<EntityType?>>().Instance.ValueChanged.InvokeAsync(EntityType.Exercise));
        page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("[]", "exercises.import.json"));
        page.WaitForAssertion(() => page.Markup.Should().Contain("exercises.import.json"));
        await page.FindAll("button").Single(button => button.TextContent.Trim() == "Preview").ClickAsync();
        page.WaitForAssertion(() => page.Find("tbody").TextContent.Should().Contain("Strength").And.Contain("Mobility"));
        var state = Services.GetRequiredService<IState<EntityImportState>>();
        state.Value.SelectedIds.Should().Equal("strength");
        state.Value.Preview!.Items[0].Resolved.Should().Contain(property => property.Name == "Step 1 Execution" && property.Value == "Pause at bottom");
        var confirming = page.FindAll("button").Single(button => button.TextContent.Trim() == "Import (1)").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Find(".mud-dialog").TextContent.Should().Contain("Import 1 selected entries?"));
        await dialogs.FindAll("button").Single(button => button.TextContent.Trim() == "Import").ClickAsync();
        await confirming;
        page.WaitForAssertion(() => page.Markup.Should().Contain("Import completed.").And.Contain("Export (1)"));
        exerciseHandler.Executed!.SelectedItemIds.Should().Equal("strength");
        state.Value.Batch!.ExportableIds.Should().Equal(exerciseHandler.Id);
        await exerciseHandler.Refreshed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var exporting = page.FindAll("button").Single(button => button.TextContent.Trim() == "Export (1)").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Find(".mud-dialog input").GetAttribute("value").Should().Be("exercises.import.json"));
        await dialogs.FindAll(".mud-dialog button").Single(button => button.TextContent.Trim() == "Cancel").ClickAsync();
        await exporting;
    }

    private sealed class ExerciseImportHttpHandler : HttpMessageHandler
    {
        public Guid Id { get; } = Guid.NewGuid();
        public ExerciseImportExecuteDTO? Executed { get; private set; }
        public TaskCompletionSource Refreshed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var valid = new ExerciseImportEntryDTO
            {
                ItemId = "strength", SourceJson = "{}", Status = ImportItemStatus.Create, ChangedFields = [], Errors = [],
                Resolved = new ExerciseImportValuesDTO { Id = Id, Name = "Strength", NameKey = "strength", Aliases = [], Steps = [new() { Sequence = 1, Movement = "Squat", Target = "5 repetitions", ExecutionDetails = "Pause at bottom" }], Translations = [] }
            };
            var invalid = new ExerciseImportEntryDTO
            {
                ItemId = "mobility", SourceJson = "{}", Status = ImportItemStatus.Invalid, ChangedFields = [], Errors = ["Invalid category"],
                Input = new ExerciseImportValuesDTO { Name = "Mobility", NameKey = "mobility", Aliases = [], Translations = [] }
            };
            object result;
            if (request.RequestUri!.AbsolutePath.EndsWith("/preview"))
            {
                result = new ExerciseImportPreviewResultDTO { Items = [valid, invalid], Errors = [] };
            }
            else if (request.RequestUri.AbsolutePath.EndsWith("/execute"))
            {
                Executed = JsonSerializer.Deserialize<ExerciseImportExecuteDTO>(await request.Content!.ReadAsStringAsync(cancellationToken));
                invalid.Status = ImportItemStatus.NotSelected;
                result = new ExerciseImportBatchResultDTO { Items = [valid, invalid], Committed = true, Errors = [] };
            }
            else
            {
                Refreshed.TrySetResult();
                result = Array.Empty<ExerciseGetDTO>();
            }
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(result), Encoding.UTF8, "application/json") };
        }
    }

    [Fact]
    public async Task WorkoutUsesSharedPageSelectionExecutionRefreshAndExport()
    {
        await Services.GetRequiredService<IStore>().InitializeAsync();
        Render<MudPopoverProvider>();
        var dialogs = Render<MudDialogProvider>();
        var page = Render<ImportPage>();
        await page.InvokeAsync(() => page.FindComponent<MudSelect<EntityType?>>().Instance.ValueChanged.InvokeAsync(EntityType.Workout));
        page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("[]", "workouts.import.json"));
        page.WaitForAssertion(() => page.Markup.Should().Contain("workouts.import.json"));
        await page.FindAll("button").Single(button => button.TextContent.Trim() == "Preview").ClickAsync();
        page.WaitForAssertion(() => page.Find("tbody").TextContent.Should().Contain("Strength").And.Contain("Mobility"));
        var state = Services.GetRequiredService<IState<EntityImportState>>();
        state.Value.SelectedIds.Should().Equal("strength");
        state.Value.Preview!.Items[0].Resolved.Should().Contain(property => property.Name == "Blocks" && property.Value == "[]");
        var confirming = page.FindAll("button").Single(button => button.TextContent.Trim() == "Import (1)").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Find(".mud-dialog").TextContent.Should().Contain("Import 1 selected entries?"));
        await dialogs.FindAll("button").Single(button => button.TextContent.Trim() == "Import").ClickAsync();
        await confirming;
        page.WaitForAssertion(() => page.Markup.Should().Contain("Import completed.").And.Contain("Export (1)"));
        workoutHandler.Executed!.SelectedItemIds.Should().Equal("strength");
        state.Value.Batch!.ExportableIds.Should().Equal(workoutHandler.Id);
        await workoutHandler.Refreshed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var exporting = page.FindAll("button").Single(button => button.TextContent.Trim() == "Export (1)").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Find(".mud-dialog input").GetAttribute("value").Should().Be("workouts.import.json"));
        await dialogs.FindAll(".mud-dialog button").Single(button => button.TextContent.Trim() == "Cancel").ClickAsync();
        await exporting;
    }

    private sealed class WorkoutImportHttpHandler : HttpMessageHandler
    {
        public Guid Id { get; } = Guid.NewGuid();
        public WorkoutImportExecuteDTO? Executed { get; private set; }
        public TaskCompletionSource Refreshed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var valid = new WorkoutImportEntryDTO
            {
                ItemId = "strength", SourceJson = "{}", Status = ImportItemStatus.Create, ChangedFields = [], Errors = [],
                Resolved = new WorkoutImportValuesDTO { Id = Id, Name = "Strength", NameKey = "strength", Blocks = "[]", Translations = [] }
            };
            var invalid = new WorkoutImportEntryDTO
            {
                ItemId = "mobility", SourceJson = "{}", Status = ImportItemStatus.Invalid, ChangedFields = [], Errors = ["Invalid category"],
                Input = new WorkoutImportValuesDTO { Name = "Mobility", NameKey = "mobility", Blocks = "[]", Translations = [] }
            };
            object result;
            if (request.RequestUri!.AbsolutePath.EndsWith("/preview"))
            {
                result = new WorkoutImportPreviewResultDTO { Items = [valid, invalid], Errors = [] };
            }
            else if (request.RequestUri.AbsolutePath.EndsWith("/execute"))
            {
                Executed = JsonSerializer.Deserialize<WorkoutImportExecuteDTO>(await request.Content!.ReadAsStringAsync(cancellationToken));
                invalid.Status = ImportItemStatus.NotSelected;
                result = new WorkoutImportBatchResultDTO { Items = [valid, invalid], Committed = true, Errors = [] };
            }
            else
            {
                Refreshed.TrySetResult();
                result = Array.Empty<WorkoutGetDTO>();
            }
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(result), Encoding.UTF8, "application/json") };
        }
    }

    private sealed class ImportHttpHandler : HttpMessageHandler
    {
        public Guid Id { get; } = Guid.NewGuid();
        public EquipmentImportExecuteDTO? Executed { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var valid = new EquipmentImportEntryDTO { ItemId = "barbell", SourceJson = "{}", Status = ImportItemStatus.Create,
                ChangedFields = [], Errors = [], Resolved = new EquipmentImportValuesDTO { Id = Id, Name = "Barbell", NameKey = "barbell", Aliases = [], SupportedConfigurationTypes = [], Translations = [] } };
            var invalid = new EquipmentImportEntryDTO { ItemId = "bench", SourceJson = "{}", Status = ImportItemStatus.Invalid,
                ChangedFields = [], Errors = ["Invalid Equipment"], Input = new EquipmentImportValuesDTO { Name = "Bench", NameKey = "bench", Aliases = [], SupportedConfigurationTypes = [], Translations = [] } };
            object result;
            if (request.RequestUri!.AbsolutePath.EndsWith("/preview"))
            {
                result = new EquipmentImportPreviewResultDTO { Items = [valid, invalid], Errors = [] };
            }
            else if (request.RequestUri.AbsolutePath.EndsWith("/execute"))
            {
                Executed = JsonSerializer.Deserialize<EquipmentImportExecuteDTO>(await request.Content!.ReadAsStringAsync(cancellationToken));
                invalid.Status = ImportItemStatus.NotSelected;
                result = new EquipmentImportBatchResultDTO { Items = [valid, invalid], Committed = true, Errors = [] };
            }
            else
            {
                result = Array.Empty<EquipmentGetDTO>();
            }
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(result), Encoding.UTF8, "application/json") };
        }
    }
}
