using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Tests.Store.Common;

public sealed class EntityExportEffectsTests
{
    [Theory]
    [InlineData(EntityType.Equipment, "equipment", "equipmentIds")]
    [InlineData(EntityType.MovementCategory, "movement-categories", "entityIds")]
    [InlineData(EntityType.Muscle, "muscles", "entityIds")]
    [InlineData(EntityType.Movement, "movements", "entityIds")]
    [InlineData(EntityType.Exercise, "exercises", "entityIds")]
    [InlineData(EntityType.Workout, "workouts", "entityIds")]
    public async Task ExportUsesCorrespondingGeneratedClientAndSelectedIdentifiers(
        EntityType entity, string route, string idProperty)
    {
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid() };
        using var handler = new HttpProbe();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://export.test") };
        var effects = new EntityExportEffects(
            new ManagementEquipmentClient(http),
            new ManagementMovementCategoriesClient(http),
            new ManagementMusclesClient(http),
            new ManagementMovementsClient(http),
            new ManagementExercisesClient(http),
            new ManagementWorkoutsClient(http),
            new PRLabLogger());
        var action = new ExportImportOperation(Guid.NewGuid(), entity, ids, route, route, default);
        var dispatcher = new Dispatcher();
        var actions = new List<object>();
        dispatcher.ActionDispatched += (_, args) => actions.Add(args.Action);

        await effects.ExportAsync(action, dispatcher);

        handler.Path.Should().Be($"/api/management/{route}/export");
        using var request = JsonDocument.Parse(handler.Body!);
        request.RootElement.GetProperty(idProperty).EnumerateArray().Select(id => id.GetGuid()).Should().Equal(ids);
        var result = actions.Should().ContainSingle().Which.Should().BeOfType<ExportFileSuccessAction>().Subject;
        result.RequestId.Should().Be(action.RequestId);
        Encoding.UTF8.GetString(result.Content).Should().Be("[]");
    }

    private sealed class HttpProbe : HttpMessageHandler
    {
        public string? Path { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Path = request.RequestUri!.AbsolutePath;
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("[]", Encoding.UTF8, "application/json")
            };
        }
    }
}
