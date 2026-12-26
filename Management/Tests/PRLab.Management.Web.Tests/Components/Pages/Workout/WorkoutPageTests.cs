using System.Net;
using System.Text;
using System.Text.Json;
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
using PRLab.Management.Web.Components.Forms.Workout;
using PRLab.Management.Web.Components.Pages.Workout;
using PRLab.Management.Web.Modularity;
using PRLab.Management.Web.Store.Workout;

namespace PRLab.Management.Web.Tests.Components.Pages.Workout;

public sealed class WorkoutPageTests : BunitContext, IAsyncLifetime
{
    private readonly WorkoutHttpHandler handler = new();
    private readonly HttpClient http;

    public WorkoutPageTests()
    {
        http = new HttpClient(handler) { BaseAddress = new Uri("https://workout.test") };
        Services.AddMudServices();
        Services.AddManagementStore();
        Services.AddSingleton<IManagementExportsClient>(new ManagementExportsClient(new HttpClient()));
        Services.AddSingleton<IManagementWorkoutsClient>(new ManagementWorkoutsClient(http));
        Services.AddSingleton<IManagementExercisesClient>(new ManagementExercisesClient(http));
        Services.AddSingleton<IManagementMovementsClient>(new ManagementMovementsClient(http));
        Services.AddSingleton<IManagementEquipmentClient>(new ManagementEquipmentClient(http));
        Services.AddSingleton<IManagementVisibilityClient>(new ManagementVisibilityClient(http));
        Services.AddSingleton<IManagementMusclesClient>(new ManagementMusclesClient(http));
        Services.AddSingleton<IManagementMovementCategoriesClient>(new ManagementMovementCategoriesClient(http));
        Services.AddSingleton<IAppLogger>(new PRLabLogger("Workout tests"));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    async Task IAsyncLifetime.InitializeAsync()
    {
        await Services.GetRequiredService<IStore>().InitializeAsync();
        Render<MudPopoverProvider>();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        http.Dispose();
    }

    [Fact]
    public async Task ListUsesGridSelectionAndUpdatesVisibilityThroughTheSharedEndpoint()
    {
        var dialogs = Render<MudDialogProvider>();
        var page = Render<WorkoutPage>();
        page.WaitForAssertion(() => page.Find("tbody").TextContent.Should().Contain(handler.Workout.Name));
        Button(page, "Export").HasAttribute("disabled").Should().BeTrue();
        await page.Find("thead input[type='checkbox']").ChangeAsync(new ChangeEventArgs { Value = true });
        var exporting = Button(page, "Export (1)").ClickAsync();
        dialogs.WaitForAssertion(() =>
        {
            dialogs.Find(".mud-dialog-title").TextContent.Should().Contain("Export workout");
            dialogs.Find(".mud-dialog input").GetAttribute("value").Should().Be("workouts.import.json");
        });
        await Button(dialogs, "Cancel").ClickAsync();
        await exporting;

        var selector = page.FindComponent<PRLabVisibilitySelector>();
        await page.InvokeAsync(() => selector.Instance.ValueChanged.InvokeAsync(VisibilityScope.Public));
        page.WaitForAssertion(() => Services.GetRequiredService<IState<WorkoutState>>().Value.Items.Single()
            .Visibility.Should().Be(VisibilityScope.Public));
        handler.VisibilityPath.Should().EndWith($"/visibility/Workout/{handler.Workout.Id}");
    }

    [Fact]
    public async Task CreateStagesNestedChangesAndValidatesBeforeSubmitting()
    {
        var page = Render<WorkoutCreate>();
        await page.Find("form").SubmitAsync();
        handler.Post.Should().BeNull();
        await Input(page, "Name", "New workout");
        await Button(page, "Add block").ClickAsync();
        await Input(page, "Block name", "Warmup");
        await Button(page, "Add segment").ClickAsync();
        await Input(page, "Segment name", "Mobility");
        await Button(page, "Add step").ClickAsync();
        await page.Find("form").SubmitAsync();
        handler.Post.Should().BeNull();

        var stepKind = page.FindComponents<MudSelect<WorkoutStepKind>>().Single();
        await page.InvokeAsync(() => stepKind.Instance.ValueChanged.InvokeAsync(WorkoutStepKind.Instruction));
        await Input(page, "Step notes", "Start slowly");
        await page.Find("form").SubmitAsync();

        page.WaitForAssertion(() => handler.Post.Should().NotBeNull());
        using var json = JsonDocument.Parse(handler.Post!);
        var step = json.RootElement.GetProperty("blocks")[0].GetProperty("block").GetProperty("segments")[0].GetProperty("steps")[0];
        step.GetProperty("stepKind").GetString().Should().Be("Instruction");
        step.GetProperty("sequence").GetInt32().Should().Be(1);
        step.GetProperty("notes").GetString().Should().Be("Start slowly");
    }

    [Fact]
    public async Task EditSavesOnlyOnConfirmationAndSendsExplicitClearsAndExistingIds()
    {
        var dialogs = Render<MudDialogProvider>();
        var page = Render<WorkoutEdit>(parameters => parameters.Add(component => component.Id, handler.Workout.Id));
        page.WaitForAssertion(() => page.FindComponents<WorkoutForm>().Should().ContainSingle());
        await Input(page, "Name", "Updated workout");
        await Input(page, "Description", string.Empty);

        var submitting = page.Find("form").SubmitAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm update"));
        handler.Put.Should().BeNull();
        await Button(dialogs, "Cancel").ClickAsync();
        await submitting;
        handler.Put.Should().BeNull();
        page.FindComponent<WorkoutForm>().Instance.Model.Name.Should().Be("Updated workout");

        submitting = page.Find("form").SubmitAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm update"));
        await Button(dialogs, "Save changes").ClickAsync();
        await submitting;
        page.WaitForAssertion(() => handler.Put.Should().NotBeNull());
        using var json = JsonDocument.Parse(handler.Put!);
        json.RootElement.GetProperty("description").ValueKind.Should().Be(JsonValueKind.Null);
        json.RootElement.GetProperty("estimatedDuration").ValueKind.Should().Be(JsonValueKind.Null);
        json.RootElement.GetProperty("blocks")[0].GetProperty("id").GetGuid().Should().Be(handler.Workout.Blocks.Single().Id);
    }

    [Fact]
    public async Task DetailsIsReadOnlyAndRequiresDeletionConfirmation()
    {
        var dialogs = Render<MudDialogProvider>();
        var page = Render<WorkoutDetails>(parameters => parameters.Add(component => component.Id, handler.Workout.Id));
        page.WaitForAssertion(() => page.Markup.Should().Contain("Main segment"));
        page.FindAll("input,select,textarea").Should().BeEmpty();
        var exercise = handler.Workout.Blocks.Single().Block.Segments.Single().Steps.Last().Exercise!;
        page.FindAll("a").Single(link => link.TextContent.Trim() == exercise.Name).GetAttribute("href")
            .Should().Be(ManagementRoutes.Workout.WithOrigin(ManagementRoutes.Exercise.GetDetails(exercise.Id), handler.Workout.Id));
        var deleting = Button(page, "Delete").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.Markup.Should().Contain("Confirm deletion"));
        handler.DeleteCount.Should().Be(0);
        await Button(dialogs, "Delete").ClickAsync();
        await deleting;
        page.WaitForAssertion(() => handler.DeleteCount.Should().Be(1));
        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith(ManagementRoutes.Workout.List);
    }

    private static AngleSharp.Dom.IElement Button<T>(IRenderedComponent<T> fragment, string label) where T : IComponent =>
        fragment.FindAll("button").Single(button => button.TextContent.Trim() == label);

    private static Task Input(IRenderedComponent<IComponent> fragment, string label, string value) =>
        fragment.FindComponents<MudTextField<string>>().Single(field => field.Instance.Label == label)
            .Find("input,textarea").InputAsync(new ChangeEventArgs { Value = value });

    private sealed class WorkoutHttpHandler : HttpMessageHandler
    {
        public WorkoutGetDTO Workout { get; } = new()
        {
            Id = Guid.NewGuid(), Name = "Training", Description = new() { Content = "Training description" },
            Blocks = [new()
            {
                Id = Guid.NewGuid(), Sequence = 1, Block = new()
                {
                    Id = Guid.NewGuid(), Name = "Main block", RepeatPrescription = new() { RepeatCount = 1 },
                    Segments = [new()
                    {
                        Id = Guid.NewGuid(), Sequence = 1, Name = "Main segment", Intent = new(),
                        Steps = [new() { Id = Guid.NewGuid(), Sequence = 1, StepKind = WorkoutStepKind.Instruction, Notes = "Begin" },
                            new() { Id = Guid.NewGuid(), Sequence = 2, StepKind = WorkoutStepKind.Exercise,
                                Exercise = new() { Id = Guid.NewGuid(), Name = "Front squat", Blocks = [] }, Prescription = new() }]
                    }]
                }
            }]
        };

        public string? Post { get; private set; }
        public string? Put { get; private set; }
        public int DeleteCount { get; private set; }
        public string? VisibilityPath { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.Method == HttpMethod.Post)
            {
                Post = await request.Content!.ReadAsStringAsync(ct);
                return Json(Workout, HttpStatusCode.Created);
            }
            if (request.Method == HttpMethod.Put && request.RequestUri!.AbsolutePath.Contains("/visibility/", StringComparison.Ordinal))
            {
                VisibilityPath = request.RequestUri.AbsolutePath;
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }
            if (request.Method == HttpMethod.Put)
            {
                Put = await request.Content!.ReadAsStringAsync(ct);
                return Json(Workout, HttpStatusCode.OK);
            }
            if (request.Method == HttpMethod.Delete)
            {
                DeleteCount++;
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            var path = request.RequestUri!.AbsolutePath;
            if (path.EndsWith(Workout.Id.ToString(), StringComparison.OrdinalIgnoreCase)) return Json(Workout, HttpStatusCode.OK);
            return path.EndsWith("/workouts", StringComparison.OrdinalIgnoreCase)
                ? Json(new[] { Workout }, HttpStatusCode.OK) : Json(Array.Empty<object>(), HttpStatusCode.OK);
        }

        private static HttpResponseMessage Json<T>(T response, HttpStatusCode status) => new(status)
        {
            Content = new StringContent(JsonSerializer.Serialize(response), Encoding.UTF8, "application/json")
        };
    }
}
