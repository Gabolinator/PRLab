using System.Net;
using System.Text;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Fluxor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using PRLab.ApiClient;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Components.Pages.Import;
using PRLab.Management.Web.Modularity;
using PRLab.Management.Web.Store.WorkoutAnalysis;

namespace PRLab.Management.Web.Tests.Components.Pages;

public sealed class WorkoutAnalysisPanelTests : BunitContext, IAsyncLifetime
{
    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;
    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    [Fact]
    public async Task LocalProfileAndSourceUploadThenValidateAndHandOffWithoutUploadingAgain()
    {
        using var handler = new AnalysisProbe();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://analysis.test") };
        Services.AddMudServices();
        Services.AddManagementStore();
        Services.AddManagementImport();
        Services.AddPRLabManagementClients(http.BaseAddress);
        Services.AddSingleton<IManagementWorkoutsClient>(new ManagementWorkoutsClient(http));
        Services.AddSingleton<IManagementExercisesClient>(new ManagementExercisesClient(http));
        Services.AddSingleton<IManagementMovementsClient>(new ManagementMovementsClient(http));
        Services.AddSingleton<IManagementEquipmentClient>(new ManagementEquipmentClient(http));
        Services.AddSingleton<IManagementUsersClient>(new ManagementUsersClient(http));
        Services.AddSingleton<IAppLogger>(new PRLabLogger());
        JSInterop.Mode = JSRuntimeMode.Loose;
        await Services.GetRequiredService<IStore>().InitializeAsync();
        Render<MudPopoverProvider>();
        WorkoutReviewGenerationDTO? handedOff = null;
        var panel = Render<WorkoutAnalysisPanel>(parameters => parameters
            .Add(item => item.Handoff, EventCallback.Factory.Create<WorkoutReviewGenerationDTO>(this, result => handedOff = result)));
        panel.WaitForAssertion(() => panel.Markup.Should().Contain("Server profile"));
        panel.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("workbook", "source.xlsx"));
        await panel.Find("input[type=checkbox]").ChangeAsync(new ChangeEventArgs { Value = true });
        panel.FindComponents<InputFile>()[1].UploadFiles(InputFileContent.CreateFromText("{}", "local.json"));
        await panel.FindAll("button").Single(button => button.TextContent.Trim() == "Analyze").ClickAsync();
        panel.WaitForAssertion(() => panel.Markup.Should().Contain("Reviewed workout"));
        await panel.FindAll("button").Single(button => button.TextContent.Trim() == "Validate corrections").ClickAsync();
        panel.WaitForAssertion(() => panel.Markup.Should().Contain("1 selected"));
        await panel.FindAll("button").Single(button => button.TextContent.Trim() == "Continue to import preview").ClickAsync();
        panel.WaitForAssertion(() => handedOff.Should().NotBeNull());
        handler.Multipart.Should().Contain("source.xlsx").And.Contain("local.json");
        handler.AnalysisCalls.Should().Be(1);
        handler.ValidationCalls.Should().Be(1);
    }

    private sealed class AnalysisProbe : HttpMessageHandler
    {
        private readonly Guid session = Guid.NewGuid();
        private readonly Guid workout = Guid.NewGuid();
        public string? Multipart { get; private set; }
        public int AnalysisCalls { get; private set; }
        public int ValidationCalls { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path.EndsWith("/analysis/profiles"))
                return Json(new { profiles = new[] { new { id = "default", displayName = "Default" } }, defaultProfile = "default", maxWorkbookBytes = 1024, maxProfileBytes = 1024, supportedExtensions = new[] { ".xlsx" } });
            if (path.EndsWith("/analysis"))
            {
                AnalysisCalls++;
                Multipart = await request.Content!.ReadAsStringAsync(ct);
                return Json(new
                {
                    review = new { sessionId = session, revision = 0, workouts = new[] { new
                    {
                        id = workout, name = "Reviewed workout", blocks = Array.Empty<object>(), origin = "Imported", visibility = "Private",
                        provenance = new { sourceType = "File", sourceName = "source.xlsx", importProfile = "Local", importedAt = DateTimeOffset.UtcNow }
                    } } }, historicalDiagnostics = Array.Empty<object>()
                });
            }
            if (path.EndsWith("/analysis/validate"))
            {
                ValidationCalls++;
                return Json(new { sessionId = session, revision = 0, digest = "validated", diagnostics = Array.Empty<object>() });
            }
            if (path.EndsWith("/analysis/generate"))
                return Json(new { validation = new { sessionId = session, revision = 0, digest = "validated", diagnostics = Array.Empty<object>() },
                    json = "{}", preview = new { items = Array.Empty<object>(), errors = Array.Empty<string>() } });
            return Json(Array.Empty<object>());
        }

        private static HttpResponseMessage Json(object response) => new(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(response), Encoding.UTF8, "application/json")
        };
    }
}

