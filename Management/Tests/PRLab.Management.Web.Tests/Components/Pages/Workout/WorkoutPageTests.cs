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
        Services.AddSingleton<IManagementExportsClient>(new ManagementExportsClient(http));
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
            dialogs.FindAll(".mud-dialog input").Should().Contain(input => input.GetAttribute("value") == "workouts.import.json");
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
    public async Task WorkoutExportUsesRegisteredMarkdownFormatAndExtension()
    {
        var dialogs = Render<MudDialogProvider>();
        var page = Render<WorkoutPage>();
        page.WaitForAssertion(() => page.Find("tbody").TextContent.Should().Contain(handler.Workout.Name));
        await page.Find("thead input[type='checkbox']").ChangeAsync(new ChangeEventArgs { Value = true });
        var exporting = Button(page, "Export (1)").ClickAsync();
        var dialog = dialogs.WaitForComponent<PRLabExportDialog>();
        dialog.WaitForAssertion(() => dialog.FindComponents<MudSelect<string>>().Should().ContainSingle());
        var format = dialog.FindComponent<MudSelect<string>>();
        await dialog.InvokeAsync(() => format.Instance.ValueChanged.InvokeAsync("markdown"));
        dialog.WaitForAssertion(() => dialogs.FindAll(".mud-dialog input")
            .Should().Contain(input => input.GetAttribute("value") == "workouts.md"));
        await Button(dialogs, "Export").ClickAsync();
        dialog.WaitForAssertion(() => handler.ExportFormat.Should().Be("markdown"));
        await Button(dialogs, "Cancel").ClickAsync();
        await exporting;
    }
    [Fact]
    public async Task CreateStagesNestedChangesAndValidatesBeforeSubmitting()
    {
        var page = Render<WorkoutCreate>();
        await page.Find("form").SubmitAsync();
        handler.Post.Should().BeNull();
        var initialForm = page.FindComponent<WorkoutForm>();
        var initialContext = initialForm.Instance.EditContext;
        var validationMessages = initialContext.GetValidationMessages().ToArray();
        validationMessages.Should().NotBeEmpty();
        var initialView = page.FindComponent<WorkoutFormattedView>();
        initialView.WaitForAssertion(() => initialView.Markup.Should().NotContain("Loading workout view formats"));
        var initialSelector = initialView.FindComponent<MudSelect<string>>();
        await initialView.InvokeAsync(() => initialSelector.Instance.ValueChanged.InvokeAsync("plain-text"));
        initialView.WaitForAssertion(() => initialView.Find("pre").Should().NotBeNull());
        await initialView.InvokeAsync(() => initialSelector.Instance.ValueChanged.InvokeAsync("structured"));
        initialContext.GetValidationMessages().Should().Equal(validationMessages);
        initialContext.IsModified().Should().BeFalse();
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
        var form = page.FindComponent<WorkoutForm>();
        var context = form.Instance.EditContext;
        var formatted = page.FindComponent<WorkoutFormattedView>();
        var selector = formatted.FindComponent<MudSelect<string>>();
        await formatted.InvokeAsync(() => selector.Instance.ValueChanged.InvokeAsync("plain-text"));
        formatted.WaitForAssertion(() => formatted.Find("pre").TextContent.Should().Contain("New workout"));
        handler.Draft!.Blocks.Single().Block!.Segments!.Single().Steps!.Single().Sequence.Should().Be(1);
        handler.Draft.Blocks.Single().Block!.Segments!.Single().Steps!.Single().Notes.Should().Be("Start slowly");
        handler.Post.Should().BeNull();
        handler.ExportedWorkoutId.Should().BeNull();
        await formatted.InvokeAsync(() => selector.Instance.ValueChanged.InvokeAsync("structured"));
        await Input(page, "Step notes", "Start gently");
        await formatted.InvokeAsync(() => selector.Instance.ValueChanged.InvokeAsync("markdown"));
        formatted.WaitForAssertion(() => formatted.Find(".workout-markdown h1").TextContent.Should().Be("New workout"));
        handler.Draft!.Blocks.Single().Block!.Segments!.Single().Steps!.Single().Notes.Should().Be("Start gently");
        page.FindComponent<WorkoutForm>().Instance.EditContext.Should().BeSameAs(context);
        await formatted.InvokeAsync(() => selector.Instance.ValueChanged.InvokeAsync("structured"));
        await page.Find("form").SubmitAsync();

        page.WaitForAssertion(() => handler.Post.Should().NotBeNull());
        using var json = JsonDocument.Parse(handler.Post!);
        var step = json.RootElement.GetProperty("blocks")[0].GetProperty("block").GetProperty("segments")[0].GetProperty("steps")[0];
        step.GetProperty("stepKind").GetString().Should().Be("Instruction");
        step.GetProperty("sequence").GetInt32().Should().Be(1);
        step.GetProperty("notes").GetString().Should().Be("Start gently");
    }

    [Fact]
    public async Task EditSavesOnlyOnConfirmationAndSendsExplicitClearsAndExistingIds()
    {
        var dialogs = Render<MudDialogProvider>();
        var page = Render<WorkoutEdit>(parameters => parameters.Add(component => component.Id, handler.Workout.Id));
        page.WaitForAssertion(() => page.FindComponents<WorkoutForm>().Should().ContainSingle());
        await Input(page, "Name", "Updated workout");
        await Input(page, "Description", string.Empty);

        var context = page.FindComponent<WorkoutForm>().Instance.EditContext;
        var formatted = page.FindComponent<WorkoutFormattedView>();
        var selector = formatted.FindComponent<MudSelect<string>>();
        await formatted.InvokeAsync(() => selector.Instance.ValueChanged.InvokeAsync("markdown"));
        formatted.WaitForAssertion(() => formatted.Find(".workout-markdown h1").TextContent.Should().Be("Updated workout"));
        handler.Draft!.Description.Should().BeNullOrEmpty();
        handler.Draft.Blocks.Single().Id.Should().Be(handler.Workout.Blocks.Single().Id);
        handler.Put.Should().BeNull();
        handler.ExportedWorkoutId.Should().BeNull();
        await formatted.InvokeAsync(() => selector.Instance.ValueChanged.InvokeAsync("plain-text"));
        formatted.WaitForAssertion(() => formatted.Find("pre").TextContent.Should().Contain("Updated workout"));
        await formatted.InvokeAsync(() => selector.Instance.ValueChanged.InvokeAsync("structured"));
        page.FindComponent<WorkoutForm>().Instance.EditContext.Should().BeSameAs(context);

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
        page.FindAll(".workout-structured input,.workout-structured select,.workout-structured textarea").Should().BeEmpty();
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

    [Fact]
    public async Task DetailsFormatsCurrentWorkoutAndCopiesTheSelectedDocument()
    {
        var page = Render<WorkoutDetails>(parameters => parameters.Add(component => component.Id, handler.Workout.Id));
        var formatted = page.WaitForComponent<WorkoutFormattedView>();
        formatted.WaitForAssertion(() => formatted.Markup.Should().NotContain("Loading workout view formats"));
        formatted.Find(".workout-structured").HasAttribute("hidden").Should().BeFalse();
        handler.ExportFormat.Should().BeNull();
        var selector = formatted.FindComponent<MudSelect<string>>();
        await formatted.InvokeAsync(() => selector.Instance.ValueChanged.InvokeAsync("plain-text"));
        formatted.WaitForAssertion(() => formatted.Find("pre").TextContent.Should().Be("Workout\n  Indented step"));
        handler.ExportedWorkoutId.Should().Be(handler.Workout.Id);
        JSInterop.SetupVoid("navigator.clipboard.writeText", "Workout\n  Indented step").SetVoidResult();
        await Button(formatted, "Copy").ClickAsync();
        JSInterop.VerifyInvoke("navigator.clipboard.writeText");
        await formatted.InvokeAsync(() => selector.Instance.ValueChanged.InvokeAsync("markdown"));
        formatted.WaitForAssertion(() => formatted.Find(".workout-markdown h1").TextContent.Should().Be("Workout"));
        formatted.Find(".workout-markdown strong").TextContent.Should().Be("Work");
        formatted.Find(".workout-structured").HasAttribute("hidden").Should().BeTrue();
        Button(page, "Edit").Should().NotBeNull();
        await formatted.InvokeAsync(() => selector.Instance.ValueChanged.InvokeAsync("structured"));
        formatted.Find(".workout-structured").HasAttribute("hidden").Should().BeFalse();
        formatted.FindAll(".workout-markdown").Should().BeEmpty();
    }

    [Fact]
    public async Task CancellingAFormattedViewAllowsAnotherFormatAndDiscardsTheOldResponse()
    {
        var page = Render<WorkoutDetails>(parameters => parameters.Add(component => component.Id, handler.Workout.Id));
        var formatted = page.WaitForComponent<WorkoutFormattedView>();
        formatted.WaitForAssertion(() => formatted.Markup.Should().NotContain("Loading workout view formats"));
        var selector = formatted.FindComponent<MudSelect<string>>();
        var delayed = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        handler.DelayNextFormat = delayed;
        await formatted.InvokeAsync(() => selector.Instance.ValueChanged.InvokeAsync("plain-text"));
        await handler.DelayedFormatStarted.Task.WaitAsync(TimeSpan.FromSeconds(3));
        formatted.WaitForAssertion(() => formatted.Markup.Should().Contain("Formatting workout"));
        await Button(formatted, "Cancel").ClickAsync();
        formatted.Markup.Should().Contain("Formatting cancelled.");
        await formatted.InvokeAsync(() => selector.Instance.ValueChanged.InvokeAsync("markdown"));
        formatted.WaitForAssertion(() => formatted.Find(".workout-markdown h1").TextContent.Should().Be("Workout"));
        delayed.TrySetResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("Stale result", Encoding.UTF8, "text/plain") });
        formatted.WaitForAssertion(() => formatted.Find(".workout-markdown strong").TextContent.Should().Be("Work"));
        formatted.Markup.Should().NotContain("Stale result");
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

        public string? ExportFormat { get; private set; }
        public Guid? ExportedWorkoutId { get; private set; }
        public WorkoutDraftDTO? Draft { get; private set; }
        public TaskCompletionSource<HttpResponseMessage>? DelayNextFormat { get; set; }
        public TaskCompletionSource DelayedFormatStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public string? Post { get; private set; }
        public string? Put { get; private set; }
        public int DeleteCount { get; private set; }
        public string? VisibilityPath { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.RequestUri!.AbsolutePath == "/api/management/exports/formats")
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("""
                        [{"id":"import-json","displayName":"Import JSON","extension":".import.json","contentType":"application/json","entityTypes":["Workout"]},
                         {"id":"plain-text","displayName":"Plain Text","extension":".txt","contentType":"text/plain","entityTypes":["Workout"]},
                         {"id":"markdown","displayName":"Markdown","extension":".md","contentType":"text/markdown","entityTypes":["Workout"]}]
                        """, Encoding.UTF8, "application/json")
                };
            }
            if (request.RequestUri.AbsolutePath == "/api/management/workouts/export")
            {
                using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
                ExportFormat = json.RootElement.GetProperty("format").GetString();
                ExportedWorkoutId = json.RootElement.GetProperty("entityIds")[0].GetGuid();
                if (DelayNextFormat is { } delayed)
                {
                    DelayNextFormat = null;
                    DelayedFormatStarted.TrySetResult();
                    return await delayed.Task;
                }
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = ExportFormat == "plain-text"
                        ? new StringContent("Workout\n  Indented step", Encoding.UTF8, "text/plain")
                        : new StringContent("# Workout\n\n**Work**", Encoding.UTF8, "text/markdown")
                };
            }
            if (request.RequestUri.AbsolutePath == "/api/management/workouts/format")
            {
                var requestBody = JsonSerializer.Deserialize<FormatWorkoutDraftDTO>(await request.Content!.ReadAsStringAsync(ct))!;
                Draft = requestBody.Workout;
                return Json(new WorkoutReviewFormattedContent
                {
                    Content = requestBody.Format == "markdown" ? $"# {Draft.Name}" : Draft.Name ?? "Draft"
                }, HttpStatusCode.OK);
            }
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
