using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Common.Logging;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.ImportExport.Export;
using PRLab.ImportExport.FromJson;
using PRLab.ImportExport.FromJson.Factory;
using PRLab.ImportExport.Modularity;
using PRLab.Infrastructure.UserServices;

namespace PRLab.Tests.InfrastructureTests;

public sealed class ImportExportIntegrationTests
{
    [Fact]
    public async Task FullCatalogCanBeReseededAndExportedThroughSourceIndependentServices()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var source = new MemorySeedSource(SeedFileNames.FileNamePerEntity.ToDictionary(
            pair => pair.Key,
            pair => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "SeedData", pair.Value))));
        using var services = new ServiceCollection()
            .AddSingleton(database.Db)
            .AddSingleton<ISystemUserProvider, DevSystemUserProvider>()
            .AddSingleton<IAppLogger>(new PRLabLogger())
            .AddSingleton<ISeedJsonSource>(source)
            .AddJsonSeedFactories()
            .AddDataSeeders()
            .AddSeedExporters()
            .BuildServiceProvider();
        using var scope = services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<IDataSeeder>();
        var exporter = scope.ServiceProvider.GetRequiredService<ISeedDataExportOrchestrator>();

        var results = await seeder.SeedAsync(options: SeedExecutionOptions.FullReseed);
        results.Select(result => result.EntityType).Should().Equal(
            EntityType.Equipment, EntityType.Muscle, EntityType.MuscleAntagonist,
            EntityType.MovementCategory, EntityType.Movement, EntityType.Exercise, EntityType.Workout);

        var exported = new Dictionary<EntityType, string>();
        foreach (var entity in SeedFileNames.FileNamePerEntity.Keys)
        {
            var json = await exporter.ExportJsonAsync(SeedReferences.GetEntityAlias(entity));
            using var document = JsonDocument.Parse(json);
            document.RootElement.GetProperty("items").GetArrayLength().Should().BeGreaterThan(0);
            exported.Add(entity, json);
        }

        source.Content = exported;
        database.Db.ChangeTracker.Clear();
        var reseed = await seeder.SeedAsync(options: SeedExecutionOptions.FullReseed);
        reseed.SelectMany(result => result.Changes)
            .Should().NotContain(change => change.Type == SeedChangeType.Created);

        var firstDefault = await seeder.SeedAsync();
        firstDefault.Should().OnlyContain(result => result.Ran);
        var secondDefault = await seeder.SeedAsync();
        secondDefault.Should().OnlyContain(result => !result.Ran);
    }

    [Fact]
    public void StreamAndTextUseIdenticalJsonOptions()
    {
        const string json = """{"format":"prlab-import","version":1,"entityType":"Equipment","items":[{"operation":"Ignore","data":{"name":"Test",}}, /* comment */]}""";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));

        JsonEquipmentImportFactory.Deserialize(stream)
            .Should().BeEquivalentTo(JsonEquipmentImportFactory.Deserialize(json));
        stream.CanRead.Should().BeTrue();
    }

    private sealed class MemorySeedSource(Dictionary<EntityType, string> content) : ISeedJsonSource
    {
        public Dictionary<EntityType, string> Content { get; set; } = content;

        public string ReadJson(EntityType entity) => Content[entity];
    }
}
