using System.IO.Compression;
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
using PRLab.ApiClient;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Components.Pages.Export;
using PRLab.Management.Web.Modularity;

namespace PRLab.Management.Web.Tests.Components.Pages;

public sealed class DatasetExportPageTests : BunitContext, IAsyncLifetime
{
    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SelectedDatasetsArePreviewedAndDeliveredAsSeparateFiles(bool useDirectory)
    {
        using var handler = new ExportProbe();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://export.test") };
        Services.AddMudServices();
        Services.AddManagementStore();
        Services.AddPRLabManagementClients(http.BaseAddress);
        Services.AddSingleton<IManagementExportsClient>(new ManagementExportsClient(http));
        Services.AddSingleton<IManagementUsersClient>(new ManagementUsersClient(http));
        Services.AddSingleton<IAppLogger>(new PRLabLogger());
        JSInterop.Mode = JSRuntimeMode.Loose;
        await Services.GetRequiredService<IStore>().InitializeAsync();
        Render<MudPopoverProvider>();
        var page = Render<ExportPage>();
        page.WaitForAssertion(() => page.FindAll("input[type=checkbox]").Should().HaveCount(2));
        foreach (var checkbox in page.FindAll("input[type=checkbox]"))
        {
            await checkbox.ChangeAsync(new ChangeEventArgs { Value = true });
        }

        JSInterop.Setup<string>("prlabExport.chooseDirectory", _ => true).SetResult(useDirectory ? "Exports" : "");
        await page.FindAll("button").Single(button => button.TextContent.Trim() == "Choose destination").ClickAsync();
        await page.FindAll("button").Single(button => button.TextContent.Trim() == "Preview").ClickAsync();
        page.WaitForAssertion(() => page.Markup.Should().Contain("2 files, 14 records"));
        JSInterop.SetupVoid("prlabExport.download", _ => true).SetVoidResult();
        JSInterop.Setup<bool>("prlabExport.saveToDirectory", _ => true).SetResult(true);
        await page.FindAll("button").Single(button => button.TextContent.Trim() == "Export").ClickAsync();
        page.WaitForAssertion(() => page.Markup.Should().Contain(useDirectory ? "Saved" : "Included in ZIP download"));

        handler.Requests.Should().Equal(("count", "Equipment"), ("count", "Muscle"), ("file", "Equipment"), ("file", "Muscle"));
        if (useDirectory)
        {
            JSInterop.Invocations.Where(invocation => invocation.Identifier == "prlabExport.saveToDirectory")
                .Select(invocation => (string)invocation.Arguments[1]!).Should().Equal("equipment.import.json", "muscles.import.json");
            return;
        }

        var download = JSInterop.VerifyInvoke("prlabExport.download");
        using var buffer = new MemoryStream((byte[])download.Arguments[1]!);
        using var archive = new ZipArchive(buffer);
        archive.Entries.Select(entry => entry.FullName).Should().Equal("equipment.import.json", "muscles.import.json");
    }

    private sealed class ExportProbe : HttpMessageHandler
    {
        public List<(string Action, string Entity)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var action = request.RequestUri!.Segments.Last();
            if (action == "users") return Json("[]");
            if (action == "formats")
            {
                return Json("""
                    [{"id":"import-json","displayName":"Import JSON","extension":".import.json","contentType":"application/json","entityTypes":["Equipment","Muscle"]}]
                    """);
            }

            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
            Requests.Add((action, body.RootElement.GetProperty("entityType").GetString()!));
            return Json(action == "count" ? """{"count":7}""" : "{}");
        }

        private static HttpResponseMessage Json(string content) => new(HttpStatusCode.OK)
        {
            Content = new StringContent(content, Encoding.UTF8, "application/json")
        };
    }
}


