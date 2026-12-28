using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using PRLab.API.Controllers.Management;
using PRLab.API.Modularity;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Modularity;
using PRLab.Common.Logging;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.ImportExport.Export;
using PRLab.ImportExport.FromJson;
using PRLab.ImportExport.Modularity;
using PRLab.Infrastructure.Modularity;
using PRLab.Infrastructure.UserServices;
using PRLab.Tests.ApplicationTests.Equipment;
using PRLab.Tests.InfrastructureTests;
using Management = PRLab.ApiClient.Management;

namespace PRLab.Tests.APITests;

public sealed class SelectedEntityExportApiTests
{
    [Fact]
    public async Task EveryEntityExportsOnlySelectedRecordsWithExistingReferencesAndCanBeReseeded()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var source = new MemorySeedSource(SeedFileNames.FileNamePerEntity.ToDictionary(
            pair => pair.Key,
            pair => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "SeedData", pair.Value))));

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(EquipmentManagementController).Assembly.GetName().Name,
            EnvironmentName = "Production"
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddPRLabControllers();
        builder.Services.AddPRLabApplication();
        builder.Services.AddSingleton(database.Db);
        builder.Services.AddEntitiesRepositories();
        builder.Services.AddSingleton<ICurrentUserService>(new CurrentUserProbe(User.New("Export admin", UserRole.Admin)));
        builder.Services.AddSingleton<ISystemUserProvider, DevSystemUserProvider>();
        builder.Services.AddSingleton<IAppLogger>(new PRLabLogger());
        builder.Services.AddSingleton<ISeedJsonSource>(source);
        builder.Services.AddJsonSeedFactories().AddDataSeeders().AddSeedExporters().AddSelectedEntityExports();
        await using var app = builder.Build();
        app.ConfigureRequestPipeline();
        app.MapEndpoints();
        await app.StartAsync();

        using var scope = app.Services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<IDataSeeder>();
        var exporter = scope.ServiceProvider.GetRequiredService<ISeedDataExportOrchestrator>();
        await seeder.SeedAsync(options: SeedExecutionOptions.FullReseed);
        database.Db.ChangeTracker.Clear();

        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        var selectedJson = new Dictionary<EntityType, string>();
        var datasetClient = new Management.ManagementExportsClient(http);
        var formats = await datasetClient.GetExportFormatsAsync();
        formats.Where(format => format.Id is "plain-text" or "markdown").Should().HaveCount(2)
            .And.OnlyContain(format => format.EntityTypes.SequenceEqual(new[] { Management.EntityType.Workout }));
        foreach (var entity in SeedFileNames.FileNamePerEntity.Keys)
        {
            var allJson = await exporter.ExportJsonAsync(SeedReferences.GetEntityAlias(entity));
            using var all = JsonDocument.Parse(allJson);
            var records = all.RootElement.GetProperty("items").EnumerateArray().ToArray();
            var datasetRequest = new Management.DatasetExportDTO
            {
                EntityType = Enum.Parse<Management.EntityType>(entity.ToString()),
                Format = "import-json"
            };
            (await datasetClient.CountDatasetAsync(datasetRequest)).Count.Should().Be(records.Length);
            using (var datasetFile = await datasetClient.ExportDatasetAsync(datasetRequest))
            using (var datasetReader = new StreamReader(datasetFile.Stream))
            using (var datasetDocument = JsonDocument.Parse(await datasetReader.ReadToEndAsync()))
            {
                var datasetRecords = datasetDocument.RootElement.GetProperty("items").EnumerateArray().ToArray();
                datasetRecords.Should().HaveCount(records.Length);
                foreach (var record in datasetRecords)
                {
                    var expected = records.Single(candidate => candidate.GetProperty("source").GetProperty("id").GetGuid() ==
                        record.GetProperty("source").GetProperty("id").GetGuid());
                    JsonElement.DeepEquals(record.GetProperty("data"), expected.GetProperty("data")).Should().BeTrue();
                }
            }

            // Prefer records with populated relations and nested structures.
            var chosen = records.OrderByDescending(record => record.GetRawText().Length).Take(2).ToArray();
            records.Length.Should().BeGreaterThan(chosen.Length);
            var ids = chosen.Select(record => record.GetProperty("source").GetProperty("id").GetGuid()).ToArray();

            if (entity == EntityType.Workout)
            {
                foreach (var format in formats.Where(format => format.Id is "plain-text" or "markdown"))
                {
                    using var readable = await new Management.ManagementWorkoutsClient(http).ExportWorkoutAsync(
                        new Management.EntityExportDTO { EntityIds = ids, Format = format.Id });
                    readable.Headers["Content-Type"].Single().Should().StartWith(format.ContentType);
                    readable.Headers["Content-Disposition"].Single().Should().Contain(format.Extension);
                    using var readableReader = new StreamReader(readable.Stream);
                    var readableText = await readableReader.ReadToEndAsync();
                    foreach (var item in chosen)
                        (format.Id == "markdown" ? readableText.Replace("\\", "", StringComparison.Ordinal) : readableText).Should().Contain(item.GetProperty("data").GetProperty("name").GetString()!);
                    readableText.Should().Contain(format.Id == "markdown" ? "\n---\n" : "----------------------------------------");
                    datasetRequest.Format = format.Id;
                    using var datasetReadable = await datasetClient.ExportDatasetAsync(datasetRequest);
                    datasetReadable.Headers["Content-Type"].Single().Should().StartWith(format.ContentType);
                    using var datasetReadableReader = new StreamReader(datasetReadable.Stream);
                    (await datasetReadableReader.ReadToEndAsync()).Should().Contain(readableText.Split('\n')[0].Trim());
                }
            }
            using var file = await RequestExportAsync(http, entity, ids);
            file.Headers["Content-Type"].Single().Should().StartWith("application/json");
            file.Headers["Content-Disposition"].Single().Should().Contain(SeedFileNames.GetSeedFileNameForEntity(entity).Replace(".seed.json", ".import.json"));
            using var reader = new StreamReader(file.Stream);
            var json = await reader.ReadToEndAsync();
            using var exported = JsonDocument.Parse(json);
            exported.RootElement.GetProperty("items").GetArrayLength().Should().Be(ids.Length);
            foreach (var record in exported.RootElement.GetProperty("items").EnumerateArray())
            {
                var expected = chosen.Single(candidate => candidate.GetProperty("source").GetProperty("id").GetGuid() == record.GetProperty("source").GetProperty("id").GetGuid());
                JsonElement.DeepEquals(record.GetProperty("data"), expected.GetProperty("data")).Should().BeTrue($"{entity} must retain its complete PRTool seed representation");
                record.GetProperty("operation").GetString().Should().Be("Create");
            }

            selectedJson.Add(entity, json);

            var invalid = await Assert.ThrowsAsync<Management.ApiException<Management.ValidationProblemDetails>>(
                () => RequestExportAsync(http, entity, []));
            invalid.StatusCode.Should().Be(400);
            var missing = await Assert.ThrowsAsync<Management.ApiException<Management.ProblemDetails>>(
                () => RequestExportAsync(http, entity, [ids[0], Guid.NewGuid()]));
            missing.StatusCode.Should().Be(404);
        }

        // An existing catalog supplies all references omitted from the selected files.
        source.Content = selectedJson;
        database.Db.ChangeTracker.Clear();
        var results = await seeder.SeedAsync(options: SeedExecutionOptions.FullReseed);
        results.SelectMany(result => result.Changes).Should().NotContain(change => change.Type == SeedChangeType.Created);
        await app.StopAsync();
    }

    private static Task<Management.FileResponse> RequestExportAsync(HttpClient http, EntityType entity, Guid[] ids)
    {
        var request = new Management.EntityExportDTO { EntityIds = ids };
        return entity switch
        {
            EntityType.Equipment => new Management.ManagementEquipmentClient(http).ExportEquipmentAsync(new Management.EquipmentExportDTO { EquipmentIds = ids }),
            EntityType.MovementCategory => new Management.ManagementMovementCategoriesClient(http).ExportMovementCategoryAsync(request),
            EntityType.Muscle => new Management.ManagementMusclesClient(http).ExportMuscleAsync(request),
            EntityType.Movement => new Management.ManagementMovementsClient(http).ExportMovementAsync(request),
            EntityType.Exercise => new Management.ManagementExercisesClient(http).ExportExerciseAsync(request),
            EntityType.Workout => new Management.ManagementWorkoutsClient(http).ExportWorkoutAsync(request),
            _ => throw new ArgumentOutOfRangeException(nameof(entity))
        };
    }

    private sealed class MemorySeedSource(Dictionary<EntityType, string> content) : ISeedJsonSource
    {
        public Dictionary<EntityType, string> Content { get; set; } = content;
        public string ReadJson(EntityType entity) => Content[entity];
    }
}
