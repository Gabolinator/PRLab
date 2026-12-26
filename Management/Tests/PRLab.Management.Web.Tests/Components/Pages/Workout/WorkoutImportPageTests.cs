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
using PRLab.Management.Web.Components.Pages.Workout;
using PRLab.Management.Web.Modularity;

namespace PRLab.Management.Web.Tests.Components.Pages.Workout;

public sealed class WorkoutExportPageTests : BunitContext, IAsyncLifetime
{
    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    [Fact]
    public async Task ImportToolbarOpensTheCentralWorkoutImporter()
    {
        using var handler = new WorkoutHttpProbe();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://workout.test") };
        ConfigureServices(http);
        await Services.GetRequiredService<IStore>().InitializeAsync();
        Render<MudPopoverProvider>();
        var page = Render<WorkoutPage>();
        page.WaitForAssertion(() => page.Find("tbody").TextContent.Should().Contain("Workout A"));
        await page.FindAll("button").Single(button => button.TextContent.Trim() == "Import").ClickAsync();
        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith(
            PRLab.Management.Web.Common.Navigation.ManagementRoutes.Import.ForEntity(nameof(EntityType.Workout),
                PRLab.Management.Web.Common.Navigation.ManagementRoutes.Workout.List));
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

    private sealed class WorkoutHttpProbe : HttpMessageHandler
    {
        public Guid FirstId { get; } = Guid.NewGuid();
        public Guid[]? SelectedIds { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Method == HttpMethod.Post && request.RequestUri!.AbsolutePath == "/api/management/workouts/export")
            {
                using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
                SelectedIds = json.RootElement.GetProperty("entityIds").EnumerateArray().Select(id => id.GetGuid()).ToArray();
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("[]", Encoding.UTF8, "application/json")
                };
            }

            var workouts = new[]
            {
                new WorkoutGetDTO { Id = FirstId, Name = "Workout A", Description = new() { Content = "" }, Blocks = [] },
                new WorkoutGetDTO { Id = Guid.NewGuid(), Name = "Workout B", Description = new() { Content = "" }, Blocks = [] }
            };
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(workouts), Encoding.UTF8, "application/json")
            };
        }
    }
}
