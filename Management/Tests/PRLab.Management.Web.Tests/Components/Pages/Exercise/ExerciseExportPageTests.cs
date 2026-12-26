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
using PRLab.Management.Web.Components.Pages.Exercise;
using PRLab.Management.Web.Modularity;

namespace PRLab.Management.Web.Tests.Components.Pages.Exercise;

public sealed class ExerciseExportPageTests : BunitContext, IAsyncLifetime
{
    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    [Fact]
    public async Task ImportToolbarOpensTheCentralExerciseImporter()
    {
        using var handler = new ExerciseHttpProbe();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://exercise.test") };
        ConfigureServices(http);
        await Services.GetRequiredService<IStore>().InitializeAsync();
        Render<MudPopoverProvider>();
        var page = Render<ExercisePage>();
        page.WaitForAssertion(() => page.Find("tbody").TextContent.Should().Contain("Exercise A"));
        await page.FindAll("button").Single(button => button.TextContent.Trim() == "Import").ClickAsync();
        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith(
            PRLab.Management.Web.Common.Navigation.ManagementRoutes.Import.ForEntity(nameof(EntityType.Exercise),
                PRLab.Management.Web.Common.Navigation.ManagementRoutes.Exercise.List));
    }

    private void ConfigureServices(HttpClient http)
    {
        Services.AddMudServices();
        Services.AddManagementStore();
        Services.AddSingleton<IManagementExportsClient>(new ManagementExportsClient(new HttpClient()));
        Services.AddSingleton<IManagementExercisesClient>(new ManagementExercisesClient(http));
        Services.AddSingleton<IManagementEquipmentClient>(new ManagementEquipmentClient(http));
        Services.AddSingleton<IManagementMovementCategoriesClient>(new ManagementMovementCategoriesClient(http));
        Services.AddSingleton<IManagementMusclesClient>(new ManagementMusclesClient(http));
        Services.AddSingleton<IManagementMovementsClient>(new ManagementMovementsClient(http));
        Services.AddSingleton<IManagementWorkoutsClient>(new ManagementWorkoutsClient(http));
        Services.AddSingleton<IManagementVisibilityClient>(new ManagementVisibilityClient(http));
        Services.AddSingleton<IAppLogger>(new PRLabLogger());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public async Task SelectedExerciseIsExportedThroughGeneratedClientAndSavedWithDefaultFilename()
    {
        using var handler = new ExerciseHttpProbe();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://exercise.test") };
        ConfigureServices(http);
        await Services.GetRequiredService<IStore>().InitializeAsync();
        Render<MudPopoverProvider>();

        var dialogs = Render<MudDialogProvider>();
        var page = Render<ExercisePage>();
        page.WaitForAssertion(() => page.Find("tbody").TextContent.Should().Contain("Exercise A"));
        await page.FindAll("tbody input[type='checkbox']")[0].ChangeAsync(new ChangeEventArgs { Value = true });
        var opening = page.FindAll("button").Single(button => button.TextContent.Trim() == "Export (1)").ClickAsync();
        dialogs.WaitForAssertion(() =>
        {
            dialogs.Find(".mud-dialog-title").TextContent.Should().Contain("Export exercise");
            dialogs.Find(".mud-dialog input").GetAttribute("value").Should().Be("exercises.import.json");
        });

        await dialogs.FindAll(".mud-dialog button").Single(button => button.TextContent.Trim() == "Export").ClickAsync();
        dialogs.WaitForAssertion(() => dialogs.FindAll(".mud-dialog button").Should().Contain(button => button.TextContent.Trim() == "Save"));
        handler.SelectedIds.Should().Equal(handler.FirstId);
        JSInterop.Setup<bool>("prlabExport.save", _ => true).SetResult(true);
        await dialogs.FindAll(".mud-dialog button").Single(button => button.TextContent.Trim() == "Save").ClickAsync();
        await opening.WaitAsync(TimeSpan.FromSeconds(5));
        JSInterop.VerifyInvoke("prlabExport.save").Arguments[0].Should().Be("exercises.import.json");
    }

    private sealed class ExerciseHttpProbe : HttpMessageHandler
    {
        public Guid FirstId { get; } = Guid.NewGuid();
        public Guid[]? SelectedIds { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Method == HttpMethod.Post && request.RequestUri!.AbsolutePath == "/api/management/exercises/export")
            {
                using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
                SelectedIds = json.RootElement.GetProperty("entityIds").EnumerateArray().Select(id => id.GetGuid()).ToArray();
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("[]", Encoding.UTF8, "application/json")
                };
            }

            var exercises = new[]
            {
                new ExerciseGetDTO { Id = FirstId, Name = "Exercise A", Description = new() { Content = "" }, Blocks = [], Aliases = [] },
                new ExerciseGetDTO { Id = Guid.NewGuid(), Name = "Exercise B", Description = new() { Content = "" }, Blocks = [], Aliases = [] }
            };
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(exercises), Encoding.UTF8, "application/json")
            };
        }
    }
}
