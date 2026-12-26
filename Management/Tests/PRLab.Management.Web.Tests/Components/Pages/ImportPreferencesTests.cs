using System.Net;
using System.Text;
using System.Text.Json;
using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Components.Common.Import;
using PRLab.Management.Web.Models.Import;

namespace PRLab.Management.Web.Tests.Components.Pages;

public sealed class ImportPreferencesTests : BunitContext, IAsyncLifetime
{
    private static readonly Guid OwnerId = Guid.NewGuid();

    public ImportPreferencesTests()
    {
        Services.AddMudServices();
        Services.AddSingleton<IManagementUsersClient>(new ManagementUsersClient(new HttpClient(new UsersHandler())
        {
            BaseAddress = new Uri("http://localhost")
        }));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;
    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    [Fact]
    public async Task AppliesBatchCreationPreferencesWithoutChangingEntityContent()
    {
        Render<MudPopoverProvider>();
        EntityImportFile? changed = null;
        var file = new EntityImportFile("equipment.import.json", """
            {"format":"prlab-import","version":1,"entityType":"Equipment","items":[{"data":{"name":"Barbell"}}]}
            """);
        var component = Render<PRLabImportPreferences>(parameters => parameters
            .Add(value => value.File, file)
            .Add(value => value.EntityType, EntityType.Equipment)
            .Add(value => value.FileChanged, value => changed = value));
        await component.InvokeAsync(() => component.FindComponent<MudSelect<DataOrigin?>>().Instance.ValueChanged.InvokeAsync(DataOrigin.Imported));
        await component.InvokeAsync(() => component.FindComponent<MudSelect<Guid?>>().Instance.ValueChanged.InvokeAsync(OwnerId));
        await component.InvokeAsync(() => component.FindComponent<MudSelect<VisibilityScope?>>().Instance.ValueChanged.InvokeAsync(VisibilityScope.Private));
        component.FindAll("button").Single(button => button.TextContent.Contains("Apply preferences")).Click();

        changed.Should().NotBeNull();
        using var document = JsonDocument.Parse(changed!.Json);
        var creation = document.RootElement.GetProperty("defaults").GetProperty("creation");
        creation.GetProperty("origin").GetString().Should().Be("Imported");
        creation.GetProperty("ownerUserId").GetGuid().Should().Be(OwnerId);
        creation.GetProperty("visibilityScope").GetString().Should().Be("Private");
        document.RootElement.GetProperty("items")[0].GetProperty("data").GetProperty("name").GetString().Should().Be("Barbell");
    }

    [Fact]
    public void MusclePreferencesDoNotExposeOwnershipOrVisibility()
    {
        Render<MudPopoverProvider>();
        var component = Render<PRLabImportPreferences>(parameters => parameters
            .Add(value => value.EntityType, EntityType.Muscle)
            .Add(value => value.File, new EntityImportFile("muscles.import.json", """
                {"format":"prlab-import","version":1,"entityType":"Muscle","items":[{"data":{"name":"Quadriceps"}}]}
                """)));

        component.Markup.Should().NotContain("Destination owner").And.NotContain("Creation visibility");
        component.FindComponents<MudSelect<ImportOperation?>>().Should().ContainSingle();
    }

    private sealed class UsersHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(new[] { new UserGetDTO
                {
                    Id = OwnerId, Name = "Destination owner", Role = UserRole.User
                } }, new JsonSerializerOptions { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } }), Encoding.UTF8, "application/json")
            });
    }
}
